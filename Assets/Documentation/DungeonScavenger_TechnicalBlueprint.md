# 🗺️ DUNGEON SCAVENGER — Technical Blueprint (Unity 2D)
> **Senior Dev Review** · Vai trò: Lead Game Developer  
> **Engine:** Unity 6 (URP 2D) · **Platform:** Android / iOS · **View:** Top-down 2D

---

## 1. KIẾN TRÚC DỰ ÁN (Project Architecture)

```
Assets/
├── _Core/
│   ├── GameManager.cs          ← Singleton điều phối toàn bộ game state
│   ├── SceneLoader.cs          ← Async scene loading
│   └── EventBus.cs             ← Decoupled event system
├── Systems/
│   ├── PCG/                    ← Procedural dungeon generation
│   ├── AI/                     ← Hero AI & Enemy FSM
│   ├── Stealth/                ← Noise & FoV system
│   ├── Inventory/              ← Backpack & item logic
│   ├── Economy/                ← Gold, Crystal, Gacha
│   └── ObjectPool/             ← Global object pooling
├── Entities/
│   ├── Player/                 ← Scavenger controller
│   ├── Heroes/                 ← AI Hero agents
│   ├── Enemies/                ← Monster FSM agents
│   └── Items/                  ← Loot, ore, collectibles
├── UI/
│   ├── HUD/
│   ├── Inventory/
│   └── Menus/
└── Data/                       ← ScriptableObjects (config data)
```

---

## 2. CORE LOOP — Luồng Game Thực Tế

```mermaid
flowchart TD
    A["🏠 Base / Lobby\n(Nâng cấp, Gacha, Shop)"] --> B["📋 Contract Screen\nChọn Dungeon + Roguelite Modifiers"]
    B --> C["⚙️ PCG: Sinh bản đồ\nBSP Tree + Cellular Automata"]
    C --> D["🗺️ In-Dungeon Session"]
    D --> E{"Điều kiện thoát?"}
    E -->|"Balo đầy\nhoặc Cổng thoát"| F["✅ Extract thành công\n100% tài nguyên"]
    E -->|"HP = 0"| G["💀 Chết\nMất 50% tài nguyên"]
    F --> H["📊 Results Screen\nBán phế liệu → Vàng"]
    G --> H
    H --> A
```

---

## 3. HỆ THỐNG PCG — Sinh Bản Đồ Hầm Ngục

> [!IMPORTANT]
> Đây là nền tảng kỹ thuật quan trọng nhất, quyết định Replayability của game.

### Thuật toán 2 pha:

**Pha 1 — BSP Tree (phân chia không gian):**
```
Bước 1: Bắt đầu với rectangle tổng thể (64x64 tiles)
Bước 2: Đệ quy chia đôi theo trục ngang/dọc (random)
         → Dừng khi kích thước < MinRoomSize (8x8)
Bước 3: Mỗi lá (leaf) → tạo 1 Room (random trong giới hạn lá đó)
Bước 4: Kết nối các phòng bằng hành lang L-shaped
```

**Pha 2 — Cellular Automata (làm mịn hang động):**
```
→ Áp dụng cho các phòng có tag "Cave" (không phải "Dungeon")
→ Chạy 5 iteration: ô nào có >= 5 hàng xóm là tường → thành tường
→ Tạo cảm giác hang động tự nhiên
```

**ScriptableObject Config:**
```csharp
[CreateAssetMenu(menuName = "PCG/DungeonConfig")]
public class DungeonConfig : ScriptableObject {
    public int mapWidth = 64, mapHeight = 64;
    public int minRoomSize = 6, maxRoomSize = 14;
    public int maxRooms = 20;
    public float oreSpawnDensity = 0.05f;
    public float crystalSpawnChance = 0.02f;
    public EnemySpawnTable enemyTable;
}
```

---

## 4. HỆ THỐNG THỰC THỂ (Entities)

### 4.1 PLAYER — Scavenger Controller

**Stats:**
| Chỉ số | Mô tả | Base | Max (nâng cấp) |
|--------|-------|------|----------------|
| `HP` | Máu | 100 | 300 |
| `Stamina` | Dùng để dash/lướt | 100 | 200 |
| `Capacity` | Số ô balo | 12 | 30 |
| `MoveSpeed` | Tốc độ di chuyển | 4.5 | 7.0 |
| `NoiseRadius` | Bán kính tiếng ồn khi đào | 3 | (giảm được) |

**Input System (New Input System):**
- **Mobile:** Virtual Joystick (trái) + Action Buttons (phải)
- **Dash:** Tiêu `30 Stamina`, invincibility frames 0.2s
- **Vacuum Tool:** Hold button → thu thập tinh thể theo bán kính
- **Pickaxe:** Hold on Ore Tile → đào khoáng sản (gây noise)

**Player MonoBehaviour Components:**
```
PlayerController.cs     → Movement, Dash, Input
PlayerStats.cs          → HP, Stamina, Capacity stats
PlayerInventory.cs      → Backpack management
ToolHandler.cs          → Vacuum / Pickaxe logic  
NoiseEmitter.cs         → Phát ra noise event khi hành động
StealthDetector.cs      → Kiểm tra overlap với Hide Spot
```

---

### 4.2 AI HERO — Autonomous KOL Agent

> [!NOTE]
> Hero AI dùng **Finite State Machine (FSM)** với 5 trạng thái. Không bao giờ chờ lệnh người chơi.

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Chase : Phát hiện Enemy trong range
    Chase --> Attack : Enemy trong tầm đánh
    Attack --> Chase : Enemy rời tầm
    Attack --> Flee : HP < 25%
    Chase --> Patrol : Mất dấu Enemy
    Flee --> Patrol : HP > 60% (hồi máu)
    Attack --> Dead : HP = 0
```

**Hero Classes (ScriptableObject-driven):**

| Class | Đặc tính đặc biệt | Rủi ro cho Player |
|-------|-------------------|------------------|
| **Knight** | Taunt kéo aggro quái | Thấp — chặn cho player |
| **Mage** | AoE blast, knockback | **Cao** — friendly fire nếu đứng gần |
| **Assassin** | Xóa quái nhanh, dash | Bỏ chạy khi <30% HP |
| **Cleric** | Heal Hero khác | Thỉnh thoảng heal nhầm player |
| **Berserker** | Càng ít HP càng mạnh | Kéo cả đàn quái về phía player |

---

### 4.3 ENEMY — Monster FSM

**Enemy Base FSM:**
```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Alert : Nghe thấy Noise
    Alert --> Patrol : Không xác nhận mối đe dọa
    Idle --> Chase : Player/Hero vào FoV
    Alert --> Chase : Xác nhận mối đe dọa
    Chase --> Attack : Trong tầm đánh
    Attack --> Chase : Mục tiêu rời tầm
    Chase --> Idle : Mất dấu (timeout 5s)
    Attack --> Dead : HP = 0
```

**Enemy Types:**

| Enemy | HP | Cơ chế đặc biệt | Loot |
|-------|-----|-----------------|------|
| **Slime** | 30 | Chết để lại vũng Acid 3s (damage/s) | Goo Crystal |
| **Goblin Thief** | 50 | Khi chạm player → ăn trộm 1 slot balo ngẫu nhiên | Stolen Junk |
| **Stone Golem** | 250 | Knock-back cực mạnh, chỉ Hero mới kill được | Rare Ore ✦ |
| **Shadow Lurker** | 80 | Vô hình cho đến khi player vào trong 2 tile | Dark Crystal |
| **Drone Guard** | 40 | Bay, bỏ qua obstacles, gây alarm toàn phòng | Tech Scrap |

**Field of View (FoV) Implementation:**
```
- Hình nón (cone shape): góc 90°–120°, tầm nhìn 6–10 tile
- Raycast-based: kiểm tra Line of Sight qua Wall tiles
- Noise Reaction: nhận event từ NoiseEmitter → chuyển sang Alert state
- Hearing Range: vòng tròn riêng biệt (không phụ thuộc FoV)
```

---

## 5. HỆ THỐNG LÉN LÚT (Stealth System)

### 5.1 Noise System

```
Nguồn noise:
  • Pickaxe đào quặng  → +25 noise/tick (radius: NoiseRadius stat)
  • Vacuum hút đồ      → +5 noise/tick (nhỏ, chấp nhận được)
  • Player chạy        → +3 noise/tick (đi bộ = 0)
  • Explosion (Mage)   → +100 noise (instant, all-room)

Khi NoiseMeter đầy (100):
  → Alert tất cả Enemy trong phòng hiện tại
  → Enemy ở phòng kế cận có 50% chance bị kéo vào
  → NoiseMeter tự giảm dần khi không hành động (decay: -5/s)
```

### 5.2 Hide Spot System

```
Hide Spots: Barrel, Bush, Crate, Shadow Zone
  → Player overlap collider → vào trạng thái Hidden
  → Khi Hidden: Enemy không phát hiện dù đứng trong FoV
  → Nhược điểm: không thể sử dụng tools khi đang nấp
  → Tín hiệu UI: icon mắt bị gạch chéo + border mờ màn hình
```

---

## 6. HỆ THỐNG INVENTORY (Backpack)

> [!TIP]
> Thiết kế theo cơ chế "weight by slot" thay vì "weight by number" để tạo quyết định chiến lược.

```
Backpack Grid: N x 4 columns (N tùy Capacity stat)
Mỗi item chiếm số slot theo kích thước:
  • Common Ore   : 1 slot   | Giá: 5 Gold
  • Crystal Shard: 1 slot   | Giá: 50 Gold  ← ưu tiên lấy
  • Rare Ore     : 2 slots  | Giá: 200 Gold ← rất đáng
  • Boss Fragment: 4 slots  | Giá: 2000 Gold ← must-pick
  • Junk Scrap   : 1 slot   | Giá: 1 Gold   ← vứt ngay

Actions:
  • Long-press item → Drop (vứt bỏ)
  • Drag & Drop → Xếp lại vị trí
  • "Auto-Sort" button → Sắp xếp theo giá trị giảm dần
```

---

## 7. PATHFINDING — A* trên Grid

```csharp
// Simplified A* flow
public List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal) {
    // 1. Priority Queue (Min-Heap) với f = g + h
    // 2. Heuristic: Manhattan Distance (top-down, 4-directional)
    // 3. Diagonal movement: chỉ cho phép nếu cả 2 tile kề không phải Wall
    // 4. Jump Point Search optimization (optional cho large maps)
    // 5. Path được cache lại, recalculate mỗi 0.3s (không phải mỗi frame)
}
```

**Tối ưu hóa:**
- Dùng `NavMesh 2D` (bộ A* plugin cho Unity) cho prototype nhanh
- Hoặc custom A* trên `Tilemap` với `TilemapCollider2D` bake
- Path recalculate interval: **0.3s** (không tính mỗi frame — tiết kiệm CPU)

---

## 8. OBJECT POOLING — Quản lý Memory

```csharp
// Sử dụng Unity's built-in ObjectPool<T> (Unity 2021+)
public class PoolManager : MonoBehaviour {
    [SerializeField] private PoolConfig[] pools;
    
    // Pools cần thiết:
    // • LootItem pool     → 200 objects
    // • DamageNumber pool → 50 objects  
    // • Particle (blood, spark, dust) → 100 objects mỗi loại
    // • Projectile pool  → 50 objects
    // • Noise Ring VFX   → 20 objects
}
```

> [!WARNING]
> **KHÔNG dùng `Instantiate/Destroy` trong gameplay loop.** Mọi object sinh ra trong dungeon phải qua PoolManager. Đây là yêu cầu bắt buộc để đạt 60 FPS trên mobile tầm trung.

---

## 9. KINH TẾ GAME (Economy Design)

### Hai loại tiền tệ:

```
GOLD (Vàng) — Soft Currency
  Kiếm từ: Bán phế liệu, Daily Quest
  Dùng để: Nâng cấp Tool, mua đồ cơ bản, Base Building

CRYSTAL (Tinh thể) — Hard Currency  
  Kiếm từ: Thu thập trong dungeon, Battle Pass, Achievement
  Dùng để: Gacha (kéo Hero), mua Drone, skip cooldown
```

### Bảng nâng cấp Tool (Ví dụ — Pickaxe):

| Level | Chi phí Gold | Hiệu quả |
|-------|-------------|---------|
| 1 | - | Base: 2s đào/tile |
| 2 | 500 | 1.7s đào/tile, -10% noise |
| 3 | 1500 | 1.4s đào/tile, -20% noise |
| 4 | 4000 | 1.0s đào/tile, -30% noise |
| 5 | 10000 | 0.7s đào/tile, -40% noise, +15% ore yield |

---

## 10. KẾ HOẠCH TRIỂN KHAI 15 TUẦN

```mermaid
flowchart LR
    W1W2["📐 Tuần 1–2\nSetup Unity Project\nTilemap + Camera\nPlayer Movement\nInput System"] --> W3W4
    W3W4["🗺️ Tuần 3–4\nPCG Dungeon Gen\nBSP Tree\nRoom Connection\nTile Painting"] --> W5W6
    W5W6["🤖 Tuần 5–6\nEnemy FSM\nA* Pathfinding\nFoV / Noise System\nHide Spots"] --> W7W8
    W7W8["⚔️ Tuần 7–8\nHero AI FSM\nHero Classes x3\nFriendly Fire\nFlee Logic"] --> W9W10
    W9W10["🎒 Tuần 9–10\nInventory System\nLoot Spawning\nObject Pooling\nTool Mechanics"] --> W11W12
    W11W12["💰 Tuần 11–12\nEconomy System\nBase/Lobby UI\nUpgrade Screen\nGacha Prototype"] --> W13W14
    W13W14["🎮 Tuần 13–14\nUI Polish & HUD\nSound & VFX\nBalance Pass\nBug Fix"] --> W15
    W15["🚀 Tuần 15\nBeta Build\nPerformance Test\n60 FPS Check\nRelease Candidate"]
```

---

## 11. CẤU TRÚC SCENE

```
Scenes/
├── Bootstrap.unity      ← Khởi tạo GameManager, load data
├── MainMenu.unity       ← Menu chính
├── Base.unity           ← Lobby, nâng cấp, shop, gacha
├── DungeonSession.unity ← Gameplay chính (additive load)
└── Results.unity        ← Màn hình kết quả
```

**Lưu dữ liệu:** `ScriptableObject + JSON serialization` cho local save.  
**AFK Reward:** Timestamp delta khi offline → tính toán reward khi login lại.

---

## 12. ĐẶC TẢ KỸ THUẬT UNITY

| Hạng mục | Lựa chọn |
|----------|---------|
| **Unity Version** | Unity 6000.0 LTS |
| **Render Pipeline** | URP 2D (Universal Render Pipeline) |
| **Tilemap** | Unity Tilemap + Rule Tiles + Random Tiles |
| **Physics** | Physics2D (Rigidbody2D Kinematic cho player) |
| **Input** | Unity Input System (New) + Joystick Pack mobile |
| **Animation** | Animator + Sprite sheets (2D Animation package) |
| **Audio** | AudioMixer + Object Pool cho SFX |
| **Save System** | PlayerPrefs (simple) → JSON + AES encrypt (production) |
| **UI Framework** | UI Toolkit (UXML/USS) hoặc uGUI (Canvas) |
| **Build Target** | Android (API 24+), iOS (14+) |

---

## 13. NHỮNG RỦI RO KỸ THUẬT VÀ CÁCH XỬ LÝ

> [!CAUTION]
> Đây là những bẫy phổ biến mà fresher thường gặp phải trong game mobile.

| Rủi ro | Giải pháp |
|--------|---------|
| FPS drop khi nhiều Enemy | Limit enemy count per room (max 8), dùng Object Pool |
| PCG sinh map lỗi (phòng không kết nối) | Validate bằng BFS/Flood Fill sau khi sinh, regenerate nếu fail |
| A* gọi quá nhiều lần | Cache path + recalculate mỗi 0.3s, dùng coroutine |
| Memory leak từ particle | Strict Object Pool, auto-return sau `duration` |
| Balance economy bị vỡ | Dùng spreadsheet để simulate trước, log analytics sau |
| Hero AI tắc đường player | NavMesh Agent priority + steering behavior |

---

## 14. BƯỚC TIẾP THEO — Thứ tự ưu tiên làm ngay

- [ ] **#1** Setup Unity project, cài URP 2D, cấu hình Input System
- [ ] **#2** Build Player Movement + Virtual Joystick (Prototype)
- [ ] **#3** Implement PCG BSP Tree tạo dungeon cơ bản
- [ ] **#4** Cài Enemy FSM đơn giản nhất (Patrol → Chase → Attack)
- [ ] **#5** Implement A* hoặc dùng AStar Pathfinding Project (free)
- [ ] **#6** Test Core Loop: Player tránh quái + loot + thoát

> [!TIP]
> **Senior Advice:** Build Vertical Slice trước — 1 dungeon nhỏ, 1 Hero AI, 1 loại quái, inventory cơ bản. Confirm "fun" trước khi build thêm feature. Đây là sai lầm #1 của sinh viên: build quá nhiều system cùng lúc mà không test gameplay feel.
