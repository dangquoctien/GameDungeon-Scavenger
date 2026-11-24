# 🎮 Tutorial Dungeon Map – “Mỏ Than Số 7”

> **Đối chiếu Story Bible** – mọi tile, sprite, và ký hiệu đều được thiết kế dựa trên lore của *Dungeon Scavenger* (công ty DungeonCorp, neon xanh lá, cảnh công nghiệp, cảnh báo HAZMAT, …).

---

## 1️⃣ Tổng quan & Kích thước
- **Kích thước:** 20 × 20 tiles (có thể mở rộng). Mỗi tile là 32 × 32 px trong Unity Tilemap.
- **Tỷ lệ:** 1 tile = 1 m² trong thế giới game.
- **Hệ thống toạ độ:** (0,0) ở góc trái‑dưới, X tăng sang phải, Y tăng lên trên.

---

## 2️⃣ Legend – Ký hiệu tile (được dùng trong bảng dưới)
| Ký hiệu | Tile Type | Mô tả (theo Story Bible) |
|---|---|---|
| `🟫` | **G** – Ground (Basic stone floor) | Đá nền tối, có vết bẩn, không có gì đặc biệt. |
| `💧` | **W** – Wall (Basic stone wall) | Tường đá thô, không thể đào. |
| `⚫` | **C** – Coal Vein floor | Đá nền có vết đá mỏ than đen, *vein* phát sáng nhẹ. |
| `🟨` | **O** – Ore Node | Địa điểm khai thác ore (vàng). Phát sáng màu vàng ( #FFD700 ). |
| `🔷` | **R** – Crystal Node | Đá pha lê hiếm, phát sáng màu tím‑xanh ( #9B30FF ). |
| `🪣` | **B** – Barrel Hide Spot | Thùng HAZMAT có nhãn “⚠️ HAZMAT”. Cho phép ẩn mình, giảm Noise. |
| `📦` | **X** – Crate Hide Spot | Thùng gỗ giao hàng có tem DungeonCorp. |
| `🚪` | **E** – Exit Gate | Cổng dịch chuyển cuối dungeon, khung neon xanh lá. |
| `🔺` | **S** – Player Spawn | Vị trí Spawn ban đầu của Scavenger. |
| `⚔️` | **K** – Hero KOL Spawn | Vị trí spawn AI Hero (được chọn ngẫu nhiên trong vòng 3‑4 tile). |
| `👾` | **M** – Monster Spawn | Điểm spawn quái (gồm Slime, Goblin, Drone). |
| `🟦` | **N** – Neon‑lit wall | Tường có dải đèn neon xanh lá (Corporate signage). |
| `🟪` | **H** – Hazard Sign | Bảng cảnh báo “Safety First™ – DungeonCorp”. |

---

## 3️⃣ Bản đồ (ASCII Grid 20 × 20)
```
20 ┌──────────────────────────────────────────────────────┐
   │ W W W W W W W W W W W W W W W W W W W W                │
19 │ W G G G G G G G G G G G G G G G G G G W                │
18 │ W G C C C G G G G G G G G G G G G G G W                │
17 │ W G C O G G G B G G G G G G G G G G G W                │
16 │ W G C G G G G G G G G G G R G G G G G W                │
15 │ W G G G G G G G G G G G G G G G G G G W                │
14 │ W G G G G G G M G G G G G G G G G G G W                │
13 │ W G G G G G G G G G G G G G G G G G G W                │
12 │ W G G G G G G G G G G G G G G G G G G W                │
11 │ W G G G G N N N N N N N N N N N N G G W                │
10 │ W G G G N H N H N H N H N H N H N G G W                │
 9 │ W G G G N N N N N N N N N N N N N G G W                │
 8 │ W G G G G G G G G G G G G G G G G G G W                │
 7 │ W G G G G G G G G G G G G G G G G G G W                │
 6 │ W G G G G G G G G G G G G G G G G G G W                │
 5 │ W G G G G G G G G G G G G G G G G G G W                │
 4 │ W G G G G G G G G G G G G G G G G G G W                │
 3 │ W G G G G G G G G G G G G G G G G G G W                │
 2 │ W G G G G G G G G G G G G G G G G G G W                │
 1 │ W G G G G G G G G G G G G G G G G G G W                │
 0 └──────────────────────────────────────────────────────┘
      0 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19

Legend:
- `W` = Wall (impassable)
- `G` = Ground (normal floor)
- `C` = Coal Vein floor (can be mined for ore)
- `O` = Ore Node (high‑value gold ore)
- `R` = Crystal Node (rare resource)
- `B` = Barrel hide spot (HAZMAT)
- `X` = Crate hide spot (DungeonCorp delivery)
- `M` = Monster spawn (Slime/Goblin/Drone mix)
- `N` = Neon‑lit wall (DungeonCorp signage)
- `H` = Hazard sign tile (Safety First™ board)
- `S` = Player Spawn (Scavenger) – locate ở **(2,2)** (đánh dấu trên bản đồ bằng `S` nếu muốn)
- `K` = Hero KOL spawn – ngẫu nhiên trong khu vực trung tâm (có thể đặt ở ` (9,10) `)
- `E` = Exit Gate – đặt ở **(18,1)** (cạnh phải‑dưới)
```

### 3.1 Vị trí quan trọng (toạ độ X, Y)
| Mục tiêu | Toạ độ (X, Y) | Ghi chú |
|---|---|---|
| **Spawn Scavenger** | (2, 2) | Bắt đầu ở góc trái‑dưới, gần đường vào. |
| **Spawn Hero KOL** | (9, 10) – 3‑4 tile ngẫu nhiên quanh đây | Được gọi “Contracted Hero” khi người chơi ký hợp đồng. |
| **Spawn Monsters** | (14, 13) – vùng trung tâm | Đa dạng Slime, Goblin Thief, Drone. |
| **Ore Node** | (5, 17) | Giá trị vàng cao, được hiển thị bằng màu vàng. |
| **Crystal Node** | (13, 16) | Vật phẩm hiếm, thu thập để mở Gacha. |
| **Barrel Hide Spot** | (8, 17) | Có nhãn HAZMAT; giảm Noise khi người chơi ẩn. |
| **Crate Hide Spot** | (12, 10) | Thùng hàng của DungeonCorp – cung cấp “Cover”. |
| **Neon‑lit Wall** | (4‑9, 11) – dải dài 6 tile | Đèn neon xanh lá, mang thương hiệu DungeonCorp. |
| **Hazard Sign** | (4‑9, 10) – xen kẽ | Bảng “Safety First™ – DungeonCorp” cảnh báo. |
| **Exit Gate** | (18, 1) | Cổng dịch chuyển, hiển thị neon xanh lá. |

---

## 4️⃣ Gameplay Flow (theo bản đồ)
1. **Spawn** – Scavenger xuất hiện tại `(2,2)` và nhận hợp đồng.
2. **Di chuyển** – Người chơi di chuyển qua *Coal Vein* `(3‑5, 15‑17)` để khai thác ore.
3. **Hide Spot** – Khi tiếng ồn tăng (đào), người chơi có thể nấp trong Barrel `(8,17)` hoặc Crate `(12,10)` để giảm Noise.
4. **Encounter** – Khi tới khu vực trung tâm `(14,13)`, quái vật (Slime, Goblin, Drone) xuất hiện và kích hoạt Noise → các Enemy chuyển sang **Alert**.
5. **Hero KOL** – Hero KOL xuất hiện ở `(9,10)` và bắt đầu tấn công quái vật; Scavenger không thể gây damage nhưng có thể **ném bình máu** để cứu Hero.
6. **Collect Resources** – Khi quái vật chết, chúng rơi **Ore** hoặc **Crystal** ở các node đã chỉ định.
7. **Exit** – Khi balo đầy hoặc HP (Stamina) cạn, người chơi chạy tới **Exit Gate** `(18,1)` để rời dungeon và tính KPI.

---

## 5️⃣ Unity Implementation Tips
- **Tilemap:** Tạo 2 Tilemap layers – `Background` (ground, coal, ore, crystal) và `Decoration` (walls, neon, signs, hide spots).  
- **Collision:** `Wall` và `Neon‑lit wall` có collider `TilemapCollider2D` + `CompositeCollider2D`.  
- **Noise System:** Khi player thực hiện **Mining** trên `C` hoặc `O` tile, tăng `NoiseMeter` (+25).  
- **Hide Spot Trigger:** Tile `B` và `X` có `TriggerCollider2D` → khi player nhập, set `isHidden = true` và giảm Noise decay.  
- **Spawn Managers:** `PlayerSpawner`, `HeroSpawner`, `EnemySpawner` đọc toạ độ từ **JSON** dưới (đính kèm).  
- **Exit Trigger:** Khi player chạm `E` → mở UI KPI, tính điểm, chuyển scene.

### 5.1 JSON config (đặt trong `Assets/Resources/MapConfig/TutorialDungeon.json`)
```json
{
  "size": [20,20],
  "playerSpawn": [2,2],
  "heroSpawn": [9,10],
  "enemySpawns": [[14,13]],
  "oreNodes": [[5,17]],
  "crystalNodes": [[13,16]],
  "hideSpots": {
    "barrel": [8,17],
    "crate": [12,10]
  },
  "exitGate": [18,1],
  "neonWalls": [[4,11],[5,11],[6,11],[7,11],[8,11],[9,11]],
  "hazardSigns": [[4,10],[5,10],[6,10],[7,10],[8,10],[9,10]]
}
```

---

## 6️⃣ Kết luận
Bản **Tutorial Dungeon – Mỏ Than Số 7** trên đây đáp ứng toàn bộ yêu cầu:
- **Cốt truyện:** Công nghiệp tăm tối, neon corporate, cảnh báo HAZMAT – mọi yếu tố đều từ Story Bible.
- **Gameplay:** Định vị Noise, Hide Spot, Resource nodes, Hero KOL, Exit Gate.
- **Áp dụng Unity:** Định dạng tile, collider, JSON config để import nhanh.

Bạn có thể sao chép **TutorialDungeonMap.md** và **TutorialDungeon.json** vào dự án Unity (`c:/My project/Assets/…`). Khi cần các sprite thực tế, hãy thay thế các tile placeholder (`Ground`, `Wall`, …) bằng các sprite đã tạo sẵn trước (Slime, Goblin, …) hoặc asset tạm thời.

---

*File này đã được lưu trong artifact directory.*
