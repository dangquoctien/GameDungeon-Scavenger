# 📖 STORY BIBLE — DUNGEON SCAVENGER
### Tài liệu Kinh Điển (Canonical Reference) — KHÔNG ĐƯỢC THAY ĐỔI KHI KHÔNG CÓ PHÉP CỦA STORY WRITER
> **Mọi asset, sprite, code logic, UI text, tên nhân vật, màu sắc đều PHẢI đối chiếu tài liệu này.**  
> Last updated: 2026-11-03 | Story Writer: [Tên bạn] | Lead Dev: Senior AI

---

## ═══ PHẦN I: THẾ GIỚI QUAN (WORLD SETTING) ═══

### 1.1 Thế Giới — Lục Địa Aetheria

**Kỷ nguyên:** *"Tư Bản Hóa Phép Thuật"* (Magical Capitalism Era)

**Bản chất thế giới:**
- Phép thuật và hầm ngục đã bị **thương mại hóa hoàn toàn**
- Hầm ngục = **mỏ tài nguyên công nghiệp** + **sân khấu giải trí livestream**
- "Anh hùng" = **KOLs được thuê** để đánh Boss kiếm view, không phải người cứu thế
- Quái vật = **sản phẩm nuôi cấy nhân tạo** của Tập đoàn để tăng drama và view
- Người nghèo = **con tốt thí** bị ký hợp đồng mồi nhử

**Tone & Atmosphere:**
- **Châm biếm xã hội** (satire) — giống Black Mirror nhưng có phép thuật
- **Tối tăm nhưng hài hước** — không phải dark fantasy thuần túy
- **Cảm giác bất công** — người chơi luôn ở dưới đáy chuỗi thức ăn

**Màu sắc thế giới:**
```
Môi trường hầm ngục:  Xám đá, nâu đất, đen tuyền
Ánh sáng kỹ thuật:    Neon xanh lá (#00FF88), Neon tím (#9B30FF)  ← "Tập đoàn"
Ánh sáng hữu cơ:      Cam lửa (#FF6B2B), Vàng ánh đèn (#FFD700)  ← "Tự nhiên"
Accent nguy hiểm:     Đỏ cảnh báo (#FF2222), Vàng độc (#AAFF00)
```

---

### 1.2 Tập Đoàn — "DungeonCorp" *(Tên nội bộ chính thức)*

> Tên đầy đủ trên biển hiệu: **"AETHERIA DUNGEON SANITATION & ENTERTAINMENT CORP."**  
> Khẩu hiệu quảng cáo: *"Hầm ngục sạch hơn. Trải nghiệm mượt hơn. Xem thoải mái hơn."*

**Bản chất thực sự:**
- Độc quyền khai thác tài nguyên khoáng sản trong mọi hầm ngục
- Bí mật **cấy ghép DNA** tạo quái vật đột biến để tăng drama cho livestream
- Nhân viên dọn dẹp (Scavenger) = **mồi nhử được trả lương thấp**
- Nếu một Scavenger chết → được thay thế bằng người mắc nợ khác ngay lập tức

**Màu nhận diện thương hiệu (Brand Color) của DungeonCorp:**
- Nền: Đen `#0A0A0A`
- Logo: Neon xanh lá `#00FF88`
- Chữ: Trắng lạnh `#E0E0E0`
- Viền cảnh báo: Vàng `#FFD700`

**Áp dụng lên UI:** Mọi màn hình "hợp đồng", "KPI", "công ty" phải dùng bộ màu này.

---

## ═══ PHẦN II: NHÂN VẬT (CHARACTERS) ═══

### 2.1 Nhân Vật Chính — THE SCAVENGER (Người Chơi)

**Tên mặc định:** `Nhân Viên #4471` *(Tập đoàn không cần biết tên thật)*  
**Biệt danh cộng đồng:** "The Rat" / "Con Chuột Hầm Ngục"

**Backstory:**
- Công dân bình thường của Aetheria, gánh món nợ khổng lồ do gia đình để lại
- Ký "Hợp đồng Lao động Rủi ro Cấp 5" với DungeonCorp để trả nợ
- Hoàn toàn **không có kỹ năng chiến đấu** — chỉ biết chạy, nấp và nhặt đồ
- Động lực: Trả đủ nợ rồi thoát khỏi DungeonCorp

**Ngoại hình (Sprite Direction):**
```
Vóc dáng:    Gầy, thấp, khom lưng (tư thế cúi người nhìn xuống đất)
Trang phục:  Áo liền quần công nhân màu xám bẩn, số #4471 in trên lưng
Mũ bảo hộ:  Mũ cứng màu vàng cũ, có đèn pin nhỏ gắn trên
Đồ nghề:    Cuốc chim cầm tay phải, máy hút bụi nhỏ đeo lưng
Balo:        Balô vải bạt màu xanh quân sự, to bản, nhìn rõ khi đầy/rỗng
Animation:   Di chuyển khom người, không ngẩng đầu → truyền đạt sự sợ hãi
```

**Trạng thái animation cần thiết:**
- `Idle` — đứng run rẩy nhìn quanh
- `Walk` — đi khom, bước nhẹ
- `Run` — chạy hoảng loạn
- `Dash` — lăn người né tránh
- `Hidden` — ngồi thu người trong thùng phuy
- `Mining` — đang đào, tiếng ồn tỏa ra
- `Vacuuming` — hút đồ, ống hút rung
- `Death` — ngã ra, bất tỉnh (không chết hẳn, bị "trừ lương")

---

### 2.2 AI Anh Hùng — THE KOLs

> **Quan trọng về lore:** Họ KHÔNG phải anh hùng thật. Họ là diễn viên hợp đồng.  
> Mỗi Hero có **brand deal riêng** hiển thị trên áo — không ai chiến đấu vì lý tưởng.

#### HERO CLASS 1: SIR IRONCLAD — "The Tank KOL"
```
Lore:        Cựu vệ sĩ hoàng gia, phá sản sau cuộc đảo chính, giờ làm KOL
             Brand deal: "SHIELD+ Energy Drink" (logo trên khiên)
Tính cách:   Nghiêm túc nhưng đang dần mất tinh thần, hay thở dài
Ngoại hình:  Giáp sắt cũ kỹ, khắc logo neon, mặt che kín
AI Behavior: Đứng chặn, kéo aggro, giữ tuyến cho Hero khác
Rủi ro:      Khi bị kéo đi, để lộ player đứng sau lưng
Palette:     Xám kim loại + Neon xanh lá (brand)
```

#### HERO CLASS 2: LYRA SPARKBLAST — "The Mage KOL"
```
Lore:        Thiên tài phép thuật 19 tuổi, nghiện livestream, không kiểm soát được sức mạnh
             Brand deal: "BOOM! Mana Potions" (logo trên áo choàng)
Tính cách:   Hào hứng quá mức, hay quên mất player đứng bên cạnh trước khi blast
Ngoại hình:  Áo choàng tím sáng, tóc cháy xém ở đầu, micro cài áo để livestream
AI Behavior: AoE liên tục, không phân biệt bạn/thù trong vùng nổ
Rủi ro:      FRIENDLY FIRE — gây damage nhầm cho Scavenger
Palette:     Tím `#7B2FBE` + Hồng neon `#FF2D9B` + hiệu ứng spark vàng
```

#### HERO CLASS 3: SHADE — "The Assassin KOL"
```
Lore:        Không rõ danh tính, chỉ ký hợp đồng qua agent, ai cũng gọi là "Shade"
             Brand deal: Không có — bí ẩn là thương hiệu
Tính cách:   Không nói chuyện, bỏ đi không báo trước khi nguy hiểm
Ngoại hình:  Áo choàng đen, mặt nạ trắng, không có feature nhận dạng
AI Behavior: Dash kill, dọn nhanh, nhưng FLEE ngay khi HP < 30%
Rủi ro:      Bỏ Scavenger một mình giữa đàn quái còn sống sót
Palette:     Đen `#1A1A1A` + Trắng lạnh `#F0F0F0` + shadow effect
```

#### HERO CLASS 4: FATHER MENDER — "The Cleric KOL"
```
Lore:        Tu sĩ bị đuổi khỏi nhà thờ vì livestream lễ cầu nguyện để kiếm tiền
             Brand deal: "HealMax™ Holy Water" (chai đeo thắt lưng)
Tính cách:   Nhiệt tình giúp đỡ nhưng kỹ năng nhắm bị lệch, heal nhầm người
Ngoại hình:  Áo tu sĩ màu trắng dính máu, thánh giá neon, kính lão dày cộm
AI Behavior: Ưu tiên heal Hero khác, thỉnh thoảng heal Scavenger (bonus)
Rủi ro:      Thấp — nhưng khi bị kéo aggro sẽ bỏ chạy hết tốc lực
Palette:     Trắng kem `#FFFDE7` + Vàng thánh `#FFD700` + đỏ máu loang
```

#### HERO CLASS 5: KRAGG — "The Berserker KOL"
```
Lore:        Cựu đấu sĩ đấu trường, bị sa thải vì "quá bạo lực cho rating gia đình"
             Brand deal: "RAGE™ Pre-workout" (xăm trên ngực)
Tính cách:   Cười sảng khoái khi đánh, không biết kiềm chế, kéo cả đàn quái
Ngoại hình:  Không mặc áo, to lớn, đầy vết sẹo, tóc đỏ bù xù
AI Behavior: Càng ít HP càng đánh mạnh, kéo aggro từ TOÀN MAP khi rage
Rủi ro:      RẤT CAO — có thể kéo quái về phía Scavenger khi đang đào quặng
Palette:     Da nâu đỏ + Đỏ máu `#8B0000` + hiệu ứng aura lửa
```

---

### 2.3 Quái Vật — THE MONSTERS

> **Lore cốt lõi:** Tất cả quái vật đều là sản phẩm biến đổi gen của DungeonCorp.  
> Chúng có **serial number** nhỏ được khắc trên người — nhưng player chỉ thấy khi zoom cận cảnh.

#### SLIME — Model số DS-001
```
Lore:        Sinh vật hữu cơ đơn giản nhất, được tiêm acid để tăng drama
Ngoại hình:  Khối nhầy xanh lá, có logo DungeonCorp nhỏ bên trong (mờ)
Cơ chế:      Chết → vũng acid 3s màu xanh vàng, KHÔNG BAY HƠI ngay
Hiệu ứng:    Chết phát ra âm thanh "pop" + logo DungeonCorp rơi ra (easter egg)
Palette:     Xanh lá `#39D353` + vàng acid `#CCFF00`
```

#### GOBLIN THIEF — Model số DS-047
```
Lore:        Goblin đường phố bị bắt và "huấn luyện" để tăng drama trộm cắp
Ngoại hình:  Nhỏ con, mặc áo tạp dề nhà bếp (bị bắt khi đang nấu ăn),
             đeo túi đầy đồ ăn trộm, mắt đỏ hoe
Cơ chế:      Va chạm Scavenger → animation "móc túi" → lấy 1 item ngẫu nhiên
Hiệu ứng:    Chạy trốn sau khi trộm, nếu bắt lại được → trả đồ + bonus
Palette:     Nâu đất `#8B4513` + xanh lá rừng `#228B22`
```

#### STONE GOLEM — Model số DS-200
```
Lore:        Cấu thành từ khoáng sản hầm ngục thuần túy, bị ép buộc tồn tại
             (có lore ẩn: Golem đang đau đớn và muốn được giải thoát)
Ngoại hình:  Khổng lồ, làm bằng đá nguyên khối, có ORE VEIN chạy dọc thân
             → Đây là lý do nó rớt Rare Ore khi chết
Cơ chế:      Chỉ Hero mới gây damage được. Scavenger KHÔNG THỂ làm gì nó.
Hiệu ứng:    Bước đi gây rung màn hình. Khi chết → vỡ ra nhiều ore fragment
Palette:     Xám đá `#696969` + Nâu quặng `#8B6914` + ánh vàng ở vết nứt
```

#### SHADOW LURKER — Model số DS-088
```
Lore:        Sinh vật thứ nguyên tối tăm, DungeonCorp thuần hóa không hoàn toàn
             → Nguy hiểm nhất về mặt lore
Ngoại hình:  Hình dạng không rõ ràng, như bóng tối có hình người,
             mắt trắng duy nhất nhìn thấy được
Cơ chế:      Vô hình hoàn toàn cho đến khi Player vào trong 2 tile
Hiệu ứng:    Xuất hiện = distortion effect màn hình + âm thanh whisper
Palette:     Đen `#000000` + tím đậm `#2D0066` + mắt trắng `#FFFFFF`
```

#### DRONE GUARD — Model số DS-300
```
Lore:        Drone bảo vệ do chính DungeonCorp lắp đặt — ironically,
             nó tấn công cả Scavenger là nhân viên của chính công ty
Ngoại hình:  Drone bay, dáng công nghiệp, logo DungeonCorp rõ ràng ở thân
             Có camera mắt đỏ, phát tín hiệu radar vòng tròn
Cơ chế:      Bay qua tường, phát alarm → triệu tập thêm quái
Hiệu ứng:    Bị phá → sparks điện + tiếng "ERROR: FRIENDLY UNIT DETECTED"
Palette:     Xám kim loại + logo neon xanh lá + mắt đỏ `#FF0000`
```

---

## ═══ PHẦN III: MÔI TRƯỜNG (ENVIRONMENT) ═══

### 3.1 Phân Loại Hầm Ngục

| Tên Hầm Ngục | Lore | Palette | Đặc điểm |
|---|---|---|---|
| **Mỏ Than Số 7** | Hầm khai thác đầu tiên bị bỏ hoang, giờ cho thuê làm sân giải trí | Đen than + cam lửa | Tutorial dungeon |
| **Khu Thí Nghiệm B-12** | Phòng lab cũ của DungeonCorp, thí nghiệm DNA thất bại bỏ lại | Trắng vô trùng + rỉ sét xanh | Mid-game, Slime nhiều |
| **Hầm Hoàng Gia Aetheria** | Lâu đài cũ bị tập đoàn mua lại, trang trí lại bằng neon | Đá cổ + neon tím | High-level |
| **Nhà Máy Bỏ Hoang** | Cơ sở công nghiệp cũ, máy móc vẫn còn hoạt động | Rỉ sét nâu + neon vàng | Drone Guard nhiều |
| **Vực Thẳm Vô Tận** | Endless mode — không có lore rõ ràng, chỉ là "sâu hơn" | Đen tuyền + ánh sao tím | End-game |

### 3.2 Quy Tắc Thiết Kế Tile

```
TƯỜNG (Wall):
  → Luôn là đá/bê-tông. Không có gỗ trong hầm sâu.
  → Có thể có GRAFFITI (chữ nhân viên cũ để lại) → Easter egg lore

SÀN (Floor):
  → Đá lát nứt nẻ + vũng nước nhỏ + rêu mốc ở góc
  → Đôi chỗ có DẤU VẾT BÀN CHÂN — dấu vết Scavenger trước đã đi qua

ORE NODE (Điểm quặng):
  → Lồng vào tường, nhìn rõ từ xa
  → Phát sáng nhẹ để player dễ nhìn thấy

HIDE SPOT (Điểm nấp):
  → Thùng phuy: Logo "⚠️ HAZMAT" của DungeonCorp
  → Bụi rậm: Mọc bất thường trong hầm → lore: "được trồng để decor cho stream"
  → Crate: Thùng giao hàng của DungeonCorp còn nguyên tem

ĐÈN CHIẾU SÁNG:
  → Đèn neon trên tường = khu vực DungeonCorp quản lý (an toàn hơn)
  → Đuốc lửa = khu vực hoang, nguy hiểm hơn
  → Vùng tối hoàn toàn = Shadow Lurker spawn zone
```

---

## ═══ PHẦN IV: NGÔN NGỮ & VĂN PHONG (TONE OF VOICE) ═══

### 4.1 Nguyên Tắc Viết Text Trong Game

**Tất cả văn bản trong game phải tuân theo:**

| Nguồn phát ngôn | Giọng điệu | Ví dụ |
|---|---|---|
| **DungeonCorp (UI chính thức)** | Lạnh lùng, corporate, HR | *"Hợp đồng lao động của bạn đã được ký. Phúc lợi tử vong: N/A."* |
| **NPC Quản Lý Robot** | Vô cảm, đọc kịch bản | *"Nhân viên #4471, KPI hôm nay là 50kg quặng. Chúc công tác thuận lợi."* |
| **Hero KOLs** | Hào hứng quá mức, nói với camera, không phải với player | *"Ký hiệu lửa nào! Boss này view sẽ phá kỷ lục mà!"* |
| **Quái vật** | Không có lời thoại. Chỉ có âm thanh.* | — |
| **Scavenger (Player)** | Không có lời thoại. Hành động thay lời.* | — |
| **Hệ thống Hợp Đồng** | Luật sư viết, đầy chú thích nhỏ | *"Điều khoản 47b: Tử vong trong ca làm việc sẽ được tính là 'từ chức tự nguyện'."* |

### 4.2 Tên Gọi Chuẩn (Terminology)

> **PHẢI dùng đúng tên này trong code, UI và mọi tài liệu:**

| Khái niệm | Tên ĐÚNG trong game | Tên SAI (không dùng) |
|---|---|---|
| Nhân vật người chơi | Scavenger / Nhân Viên #4471 | Hero, Player Character |
| AI đồng đội | KOL / Anh hùng Hợp Đồng | Companion, Ally |
| Tiền vàng | Vàng Lương (Gold) | Coin, Money |
| Tiền premium | Tinh Thể (Crystal) | Gem, Diamond |
| Chết | "Bất tỉnh — Trừ lương" | Game Over, Death |
| Thoát dungeon | "Rút lui thành công" | Win, Clear |
| Màn chơi | "Ca làm việc" | Level, Stage |
| Màn hình home | "Văn Phòng" | Home, Base |
| Nâng cấp | "Phân bổ ngân sách" | Upgrade |
| Nhiệm vụ | "KPI" | Quest, Mission |

---

## ═══ PHẦN V: CHECKLIST ĐỐI CHIẾU ═══

> [!IMPORTANT]
> Trước khi hoàn thành BẤT KỲ tính năng nào, dev phải tự hỏi 5 câu sau:

```
✅ 1. Nhân vật/asset này có bám sát lore "Tư bản hóa phép thuật" không?
✅ 2. Palette màu có đúng với bảng màu quy định của môi trường đó không?
✅ 3. Tên gọi trong UI/code có dùng đúng Terminology không?
✅ 4. Tone of voice có phù hợp với nguồn phát ngôn không?
✅ 5. Cơ chế gameplay có mâu thuẫn với lore nhân vật không?
     (VD: Scavenger KHÔNG được có khả năng tấn công — đây là lore cốt lõi)
```

---

*Tài liệu này là nguồn sự thật duy nhất (Single Source of Truth) cho dự án Dungeon Scavenger.*  
*Mọi thay đổi phải được Story Writer phê duyệt trước khi áp dụng.*
