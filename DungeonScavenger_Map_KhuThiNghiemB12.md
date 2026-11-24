# Dungeon Scavenger — Khu Thí Nghiệm B-12
## Map ca làm việc mới · thiết kế chi tiết cho Unity 2D

> Map mới dựa trên nhịp dạy chơi của **Tutorial Dungeon – Mỏ Than Số 7**: spawn an toàn → học nhặt tài nguyên → học tiếng ồn/nấp → chạm trán quái và KOL → mở đường rút lui. Bối cảnh, tên gọi, nhân vật và cơ chế tuân theo Story Bible và Technical Blueprint. Đây là một map B-12 hoàn chỉnh, không thay thế canon/tutorial Mỏ Than Số 7.

---

## 1. Ý tưởng và mục tiêu trải nghiệm

**Tên ca:** Khu Thí Nghiệm B-12 — “Lô thử nghiệm đã được nghiệm thu”  
**Vai trò:** Ca làm việc kế tiếp sau Mỏ Than Số 7, giới thiệu môi trường lab DungeonCorp và nâng độ khó vừa phải.  
**Quy mô:** 32 × 24 tile; mỗi tile 32 × 32 px (1 m²); tọa độ gốc (0,0) ở góc trái-dưới.  
**Thời lượng mục tiêu:** 6–9 phút cho lần khám phá đầu tiên.  
**Định hướng mỹ thuật:** đá xám và bê tông trắng bẩn, vệt rỉ sét xanh, kính nứt, ống dẫn, đèn xanh lá DungeonCorp; tím neon chỉ tập trung quanh khu bóng tối bị phong tỏa. Khu lab từng vô trùng nhưng bị bỏ mặc. Dấu hiệu “đẹp để livestream” đặt cạnh cảnh báo nguy hiểm thật.

### Tiền đề truyện

DungeonCorp điều Nhân Viên #4471 vào B-12 để thu hồi tinh thể và “vệ sinh sinh học sau thử nghiệm”. Những biển báo gọi các mẫu vật là tài sản, còn slime có mã DS-001. Hồ sơ rách và graffiti của nhân viên ca trước dần hé lộ rằng quái vật là sản phẩm nuôi cấy, còn cánh cửa khu tối đã bị khóa sau khi DS-088 thoát khỏi khu giam. KOL được thuê để tạo nội dung đánh quái; Scavenger vẫn chỉ có thể chạy, nấp, hút đồ và đào quặng.

### Nhịp tutorial giữ lại từ Mỏ Than Số 7

1. Spawn gần lối vào, bảng hợp đồng và lối đi dễ đọc.
2. Tài nguyên đầu tiên nằm trên nhánh ngắn, có đường quay lại.
3. Một điểm nấp đặt sau khu đào để người chơi hiểu Noise.
4. Mối đe dọa cơ bản được báo trước bằng ánh sáng/đồ vật.
5. Phòng trung tâm có quái, KOL và vật cản tạo quyết định đường đi.
6. Cổng rút lui nhìn thấy từ xa; có đường vòng loot nhưng không bắt buộc.

---

## 2. Legend

| Mã | Tile / đối tượng | Dùng trong map |
|---|---|---|
| `#` | Tường bê tông/đá không đi xuyên | Biên map, vách phòng |
| `.` | Sàn lab nứt, đi được | Nền mặc định |
| `:` | Sàn bẩn/rêu hoặc dấu chân | Trang trí; vẫn đi được |
| `c` | Mạch khoáng phổ thông | Đào được, phát tiếng ồn |
| `o` | Quặng vàng | Node giá trị cao |
| `r` | Tinh thể | Tài nguyên hiếm / currency Crystal |
| `b` | Thùng HAZMAT | Hide spot, cắt phát hiện khi ẩn |
| `x` | Thùng giao hàng DungeonCorp | Hide spot / cover |
| `n` | Mảng tường có neon xanh lá | Tường đặc, không đi xuyên |
| `h` | Biển cảnh báo / terminal | Trang trí tương tác theo ghi chú phòng |
| `g` | Kính lab | Vách đặc; kính nứt có thể cho tầm nhìn |
| `d` | Cửa tự động | Lối đi; trạng thái mở/khóa theo tiến trình |
| `s` | Spawn Scavenger | Nhân Viên #4471 |
| `k` | Điểm KOL | Spawn một KOL theo cấu hình ca |
| `m` | Spawn nhóm quái | Điểm kích hoạt encounter |
| `e` | Cổng rút lui | “Rút lui thành công” |
| `~` | Vũng axit DS-001 | Hazard tạm; 3 giây sau quái chết |
| `!` | Danger decal / laser drone | Dấu báo nguy hiểm, vị trí cụ thể mô tả bên dưới |
| `+` | Medkit HealMax™ | Loot hồi phục có thể dùng lên KOL theo gameplay hiện có |
| `=` | Ống/console/bench chắn đường | Decor hoặc cover thấp, không chặn player nếu được chỉ định |

**Quy tắc hiển thị:** `#`, `n`, `g` là vật cản; các mã còn lại đi được trừ khi encounter/hazard ghi rõ. Ký hiệu spawn, loot, node và hide spot nằm trên tile sàn, không thay loại nền bên dưới.

---

## 3. Sơ đồ tổng thể (32 × 24)

Trục X từ 0–31 trái sang phải; Y từ 0–23 dưới lên trên. Mỗi dòng dưới đây được đánh số Y. Tường ngoài bao quanh bản đồ. Hành lang chính đi từ Tây sang Đông, có nhánh phía Bắc dẫn qua phòng mẫu vật và nhánh phía Nam dẫn tới khu service. Phòng cuối phía Đông là khu giam DS-088 và cổng rút lui.

```text
Y23 ################################
Y22 #....::::....#.....g....#....e..#
Y21 #....::::....#..r..g....#........#
Y20 #..c..o......d.....g....d..h.....#
Y19 #........b...#..m..g....#....!....#
Y18 #............#.....g....#.........#
Y17 ######d##########d#########d########
Y16 #....x....#....m....#.....:........#
Y15 #.........#.........#.......r......#
Y14 #..h......d....k....d..m...........#
Y13 #.........#.........#..............#
Y12 #....c....#....+....#....b....!.....#
Y11 #.........#.........#..............#
Y10 #s..h.....d....x....d....m...........#
Y09 #.........#.........#..............#
Y08 #..c..o...#....c....#......c........#
Y07 #.........#.........#..............#
Y06 ######d##########d#########d########
Y05 #.....:....#....:....#..............#
Y04 #..........d.........d......h.......#
Y03 #....b.....#..r......#...m......g....#
Y02 #..........#.........#..........g...#
Y01 #..........d.........d..............#
Y00 ################################
```

> Sơ đồ là layout logic có thể vẽ lại thành tilemap. Các nhánh dọc chính đặt tại X≈6, 17, 27; hành lang nối các phòng theo chiều ngang tại Y≈4, 10, 14, 20. Khi dựng tilemap, dùng tọa độ quan trọng bên dưới làm chuẩn; nếu cần chỉnh ký tự để khớp ô 32×24, không đổi kết nối gameplay.

### Phân vùng và kết nối

| Khu | Tọa độ bao gần đúng | Kết nối | Vai trò |
|---|---:|---|---|
| A. Tiền sảnh tiếp nhận | x1–10, y1–6 | B ↔ hành lang dưới | Spawn, hợp đồng, hướng dẫn điều khiển |
| B. Kho bảo hộ | x1–10, y8–16 | A ↔ C | Hide spot, crate, loot phụ; dạy nấp |
| C. Hành lang quan sát | x12–21, y8–16 | B ↔ D, nối nhánh phía Bắc | KOL, kính lab và encounter nhỏ |
| D. Buồng nuôi cấy | x23–30, y8–16 | C ↔ E | Slime, Drone, điểm báo động |
| E. Kho mẫu phía Bắc | x12–21, y18–22 | C ↔ F | Quặng/tinh thể rủi ro cao, Goblin Thief |
| F. Khu cách ly tối | x23–30, y18–22 | D/E ↔ cổng | Shadow Lurker, lựa chọn loot hoặc rút lui |
| G. Service tunnel | x1–10, y18–22 | A/B ↔ lối phụ | Đường vòng kín đáo, tài nguyên và thùng nấp |

Các cửa `d` ở lối nối mở theo mặc định, ngoại trừ cửa vào F. Cửa F mở khi người chơi tương tác terminal tại D hoặc kích hoạt encounter Drone và sống sót; cổng `e` không cần đánh boss để dùng, nhằm giữ đúng loop rút lui.

---

## 4. Vị trí gameplay chính

| Thành phần | Tọa độ (X,Y) | Thiết kế / tác dụng |
|---|---:|---|
| Spawn Scavenger `s` | (2,10) | Hướng mặt về Đông, cạnh terminal hợp đồng `h` tại (4,10) |
| Spawn KOL `k` | (16,14) | Chọn 1 KOL từ roster ca; vị trí an toàn tương đối, cách cửa 2 tile |
| Spawn Slime DS-001 | (14,14), (25,14) | Encounter cơ bản và nhóm phòng nuôi cấy; giới hạn tối đa 8 enemy/phòng |
| Goblin Thief DS-047 | (16,19) | Tuần tra kho mẫu phía Bắc; có tuyến trốn về phía cửa phía Tây |
| Drone Guard DS-300 | (27,12) | Bay qua chướng ngại, alarm phòng D; không kích hoạt ngay tại spawn |
| Shadow Lurker DS-088 | (26,20) | Ẩn cho tới khi Scavenger cách ≤2 tile; chỉ ở vùng tím tối |
| Stone Golem DS-200 (tuỳ chọn) | (28,14) | Encounter elite theo biến thể khó; Hero gây damage, Scavenger chỉ né và loot sau đó |
| Quặng vàng `o` | (5,8), (5,20) | Một node sớm có nguy cơ thấp, node service route có Noise |
| Mạch quặng `c` | (3,8), (13,8), (3,20) | Dạy đào và quản lý tiếng ồn |
| Tinh thể `r` | (15,21), (18,3), (28,15) | Một mảnh rủi ro trung bình; mảnh cuối gần vùng nguy hiểm |
| Hide spot HAZMAT `b` | (5,3), (8,19), (26,12) | Một chỗ gần đầu ca, một cho nhánh vòng, một ở khu Drone |
| Hide spot crate `x` | (7,16), (16,10) | Nấp/cover; không thể dùng tool khi ẩn |
| Medkit `+` | (16,12) | HealMax™; tạo lựa chọn cứu KOL hay giữ cho Scavenger |
| Terminal cảnh báo `h` | (4,10), (27,20), (27,4) | Hướng dẫn, lore, mở cửa cách ly |
| Cổng rút lui `e` | (29,22) | Neon xanh lá; trigger Results/KPI và thoát ca |

---

## 5. Luồng khám phá và kịch bản phòng

### A — Tiền sảnh tiếp nhận (x1–10, y8–16)

- Người chơi xuất hiện tại (2,10). Dòng UI DungeonCorp: **“Nhân Viên #4471: ca B-12 đã bắt đầu. Chỉ tiêu thu hồi được điều chỉnh theo thị trường.”**
- Terminal (4,10) hiển thị KPI “Thu hồi 3 mẫu tinh thể hoặc rút lui”, kèm điều khoản nhỏ: **“Điều khoản 47b: bất tỉnh trong ca được tính là tự nguyện nghỉ việc.”**
- Không có enemy chủ động trong vùng spawn. Đặt một mảnh tinh thể thường hoặc junk dễ thấy để hướng người chơi sang hành động Vacuum.
- Lối chính mở về phía Đông; biển “AUTHORIZED SCAVENGER ONLY” dẫn tới B.

### B — Kho bảo hộ (x1–10, y8–16)

- Có crate tại (7,16), thùng HAZMAT tại (5,3) qua service route và dấu chân của Scavenger trước.
- Đặt quặng/mạch tại (3,8)/(5,8). Đào tạo Noise +25/tick; Slime ở hành lang C có thể nhận Alert nhưng chưa nên lao qua hai cửa ngay lập tức.
- Học nấp trong crate (7,16): icon mắt gạch chéo; không dùng Vacuum/Pickaxe trong khi ẩn. Nhánh service dưới có thùng `b` và tinh thể để người chơi cân nhắc rủi ro.
- Graffiti: “B-12 không vô trùng. Chỉ camera là sạch.” Đây là ghi chú nhân viên cũ, không phải lời thoại chính thức.

### C — Hành lang quan sát (x12–21, y8–16)

- Kính lab vạch phòng; bảng quảng cáo xanh lá gọi mẫu là “Tài sản sinh học có tiềm năng tăng tương tác”.
- KOL spawn tại (16,14); dùng cấu hình class hiện có. Chỉ một KOL cho map tiêu chuẩn, để giới thiệu hành vi tự trị mà không làm rối nhịp.
- Một Slime tuần tra từ (14,14). Người chơi có thể đi vòng qua cửa dưới, đứng sau KOL, hoặc lùi về crate. Nhắc bằng biển rằng KOL chiến đấu còn Scavenger không.
- Medkit (16,12) có logo HealMax™. Father Mender có thể heal nhầm; Lyra có friendly fire; Shade có thể flee <30%; Sir Ironclad giữ aggro; Kragg tăng Noise/agro toàn map khi rage. Không viết kịch bản ép một class cụ thể.

### D — Buồng nuôi cấy (x23–30, y8–16)

- Encounter chính đầu tiên: hai Slime DS-001 và một Drone Guard DS-300 (biến thể thường có thể chỉ dùng Drone + Slime để giữ độ khó tutorial).
- Radar đỏ và ánh đèn cảnh báo báo trước tầm kiểm soát Drone. Khi Drone phát alarm, gọi thêm tối đa 2 enemy từ phòng kế cận, không spawn vô hạn.
- Thùng HAZMAT tại (26,12) nằm ngoài đường quét trung tâm; người chơi có cửa sổ chạy tới nấp. Drone vẫn bay qua tường nhưng hide spot phải chặn khả năng phát hiện theo quy tắc blueprint.
- Terminal tại (27,4) hoặc terminal phía Bắc (27,20) mở cửa F. Văn bản: **“Mẫu DS-088: trạng thái ổn định theo chỉ số nội bộ. Mọi sai khác được phân loại là hao hụt.”**

### E — Kho mẫu phía Bắc (x12–21, y18–22)

- Tuyến thưởng tùy chọn: Goblin Thief tuần tra giữa túi hàng; tương tác chạm lấy ngẫu nhiên 1 slot balo rồi bỏ chạy theo lối phía Tây.
- Có tinh thể/quặng hiếm, nhưng khai thác nghe thấy trong C/F theo bán kính noise đã cấu hình.
- Người chơi bắt Goblin lại được thì nhận item trả lại và bonus junk; không bắt buộc giết (và Scavenger không có damage).
- Một log terminal kể rằng goblin bị “đào tạo hành vi trộm cắp” cho kịch bản livestream.

### F — Khu cách ly tối (x23–30, y18–22)

- Màu nền gần đen; ánh tím `#9B30FF`, độ tương phản thấp nhưng vẫn giữ tile path nhìn được. Không đặt neon xanh dọc toàn phòng để tách rõ vùng công ty kiểm soát khỏi vùng mất kiểm soát.
- Shadow Lurker DS-088 vô hình cho tới khoảng cách 2 tile. Báo trước bằng distortion, whisper, mắt trắng thoáng qua trong kính; đừng đặt loot bắt buộc ngay cạnh nó.
- Tinh thể tùy chọn ở cạnh tường đối diện lối vào. Người chơi có thể lấy nhanh rồi chạy, hoặc bỏ qua và dùng cổng rút lui phía Đông-Bắc.
- Cổng `e` (29,22) luôn cho phép **Rút lui thành công**. UI kết quả gọi tiền là **Vàng Lương**, tinh thể là **Tinh Thể**, không ghi “Victory/Level Clear”.
- Stone Golem DS-200 chỉ bật ở biến thể khó/ca nâng cao; nó là mối đe dọa sân đấu cho KOL. Scavenger không thể làm hại Golem; cơ hội loot Rare Ore chỉ xuất hiện sau khi KOL hạ nó.

---

## 6. Encounter và độ khó

### Ca tiêu chuẩn (đề xuất)

| Nhịp | Thành phần | Điều kiện kích hoạt | Bài học |
|---|---|---|---|
| Mở ca | Không có enemy cạnh spawn | Vào map | Đọc KPI, điều khiển, Vacuum |
| Nhánh tài nguyên | 1 Slime tuần tra ngoài tầm nhìn | Đào hoặc đi vào C | Noise kéo chú ý |
| Phòng quan sát | 1 KOL + 1 Slime | Bước qua cửa C | KOL tự chiến đấu; người chơi sống sót bằng di chuyển/nấp |
| Buồng nuôi | 2 Slime + 1 Drone | Mở cửa D | Alarm, hide spot và định tuyến thoát |
| Nhánh loot | 1 Goblin Thief | Bước vào E | Bảo vệ balo, đuổi theo có cân nhắc |
| Khu tối | 1 Shadow Lurker | Cách ≤2 tile hoặc chạm loot | Ánh sáng và khoảng cách báo nguy |

**Cân bằng theo blueprint:** tối đa 8 enemy chủ động trong một phòng; alarm Drone gọi tối đa 2 enemy; noise 100 alert toàn phòng và 50% khả năng kéo phòng kế cận; decay 5/giây; chạy +3 noise/tick, Vacuum +5/tick, pickaxe +25/tick. Golem là tùy chọn vì 250 HP và chỉ KOL mới gây damage.

### Biến thể ca làm việc

- **“Kiểm toán an toàn” (dễ):** Drone tắt cho tới khi người chơi mở terminal; chỉ một Slime trong D; thêm medkit.
- **“Livestream giờ vàng” (chuẩn):** cấu hình encounter ở trên; KOL được chọn ngẫu nhiên.
- **“Kiểm soát thất bại” (khó):** mở cửa F sớm, thêm Shadow Lurker hoặc Golem nhưng không vượt giới hạn 8 enemy/phòng. Kragg chỉ dùng nếu người chơi đã có công cụ thoát/nấp được giới thiệu.

---

## 7. Đạo cụ, kể chuyện môi trường và văn bản

| Vị trí | Kể chuyện bằng hình ảnh | Text/âm thanh đề xuất |
|---|---|---|
| Spawn | Máy quét hợp đồng, logo DungeonCorp xanh, vạch an toàn vàng | Robot quản lý: “KPI ca này: thu hồi theo giá thị trường. Phúc lợi tử vong: N/A.” |
| Kho bảo hộ | HAZMAT, thùng hàng, bảng “Safety First™” bị bong | Tiếng quạt thông gió, máy hút bụi xa |
| Kính quan sát | Dấu móng phía trong, camera livestream vẫn sáng | KOL nói với camera, không trực tiếp với Scavenger |
| Buồng nuôi cấy | Bể nứt, vết goo, mã DS-001 nhỏ trên vật thể | Slime chỉ phát tiếng pop; không thoại |
| Trạm Drone | Sơ đồ radar, đèn mắt đỏ, logo thân máy | “ERROR: FRIENDLY UNIT DETECTED” khi bị phá |
| Khu tối | Đèn tím chập chờn, graffiti và camera mất tín hiệu | Whisper/distortion cho DS-088, không có thoại rõ |
| Cổng | Khung neon xanh, bảng KPI | “Rút lui thành công. Tài nguyên sẽ được định giá sau khi trừ phí vệ sinh.” |

Tất cả lời KOL hướng về máy quay. Scavenger im lặng; cử chỉ, chạy và trốn truyền đạt phản ứng. Quái vật không nói. Không mô tả bất tỉnh là chết/game over.

---

## 8. Dùng asset trong thư mục nguồn

Các ảnh nguồn là JPG sheet/ảnh tham khảo, nhiều sheet có nền và chữ dính cùng hình. **Không đưa nguyên tấm JPG vào SpriteRenderer**: cần cắt frame, xóa nền, xuất PNG trong suốt và kiểm tra pivot/khung trước khi tạo animation clip. Map logic này không giả định file JPG đã là sprite trong suốt.

| Asset nguồn | Cách dùng trong map |
|---|---|
| `scavenger_sprite_sheet_1793688560243.jpg` | Scavenger #4471: cắt các frame Idle/Walk/Mining/Hidden; vùng crates minh họa prop nhưng nên tách asset riêng |
| `dungeon_scavenger_enemy_spritesheet_1793688965360.jpg` | DS-001 Slime (Idle/Death), DS-047 Goblin (Patrol/Steal), DS-300 Drone (Patrol/Alert) |
| `boss_monsters_spritesheet_1793689091775.jpg` | DS-200 Stone Golem idle/attack trong biến thể khó; Shadow Lurker silhouette/revealed làm reference cho silhouette/palette |
| `shade_assassin_sprites_1793688961293.jpg` | KOL Shade: Idle/Attack/Flee |
| `shade_assassin_sprites_blank_mask_1793688987164.jpg` | Dùng đối chiếu mask khi tạo silhouette/hiệu ứng ẩn; không thay sheet màu trong gameplay |
| `sir_ironclad_spritesheet_1793689087970.jpg` | KOL Sir Ironclad: Patrol/Attack/Flee; giữ rõ logo SHIELD+ |
| `lyra_sparkblast_pixel_sprite_1793688963865.jpg` | KOL Lyra: Idle/Cast/Celebrate; vùng cast dùng làm VFX tham chiếu, cảnh báo AoE friendly fire |
| `father_mender_sprites_1793688960381.jpg` | KOL Father Mender: Idle/Heal/Flee; medkit HealMax™ đồng bộ lore |
| `image_85dc91bc.jpg` | Tham khảo mood art Scavenger/DungeonCorp; không dùng trực tiếp làm tile hoặc sprite pixel |
| `image_27f85fd.jpg` | Tham khảo hình khối/palette cho mẫu bóng nhiều mắt; DS-088 canon vẫn dùng silhouette Shadow Lurker, không đổi lore thành quái mắt |
| `image_6b501a5b.jpg` | Tham khảo tone hình ảnh Kragg/RAGE; không thay thế sprite pixel hoặc sửa canon nhân vật |

### Quy tắc art integration

1. Tách frame theo từng panel; bỏ chữ nhãn IDLE/ATTACK khỏi sprite runtime.
2. Giữ nearest-neighbor, filter mode Point, compression phù hợp pixel art; pixel-per-unit đề xuất 32 hoặc 64 nhưng thống nhất toàn project.
3. Chốt pivot tại chân nhân vật (0.5, 0.1–0.15); quái lớn như Golem có collider riêng ở thân/chân.
4. Không dùng ảnh mood painterly làm nền tile pixel; tham khảo bố cục/ánh sáng rồi dựng tile riêng.
5. Logo DungeonCorp neon xanh; ánh sáng hữu cơ cam/vàng; vùng nguy hiểm đỏ; vùng bóng tím. Không thêm lời thoại hoặc brand deal trái Story Bible.

---

## 9. Unity implementation

### Tilemap và collider

- `Ground_Base`: tile bê tông/đá xám, 32×32 px.
- `Ground_Detail`: rêu, vết giày, goo, rỉ sét; không collider.
- `Walls`: bê tông, kính, tường neon; `TilemapCollider2D` + `CompositeCollider2D`.
- `Overhead`: ống, biển, dây điện; sorting layer cao hơn entity khi cần.
- `Interactables`: doors, terminals, ore, hide spots, exit, encounter triggers.
- Cửa kính đặc chặn path/collision nhưng có thể cho FoV qua khi kính nguyên; cửa kính nứt che tầm nhìn một phần theo thiết kế.

### Prefab cần có

`Scavenger_4471`, `KOL_*`, `Enemy_DS001`, `Enemy_DS047`, `Enemy_DS088`, `Enemy_DS200`, `Enemy_DS300`, `HideSpot_HAZMAT`, `HideSpot_Crate`, `OreNode_Common`, `OreNode_Gold`, `CrystalNode`, `Terminal_B12`, `Door_Lab`, `ExitGate_B12`, `Loot_HealMax`, `AcidPuddle`.

### Camera, FoV, ánh sáng

- Camera top-down orthographic, giữ toàn bộ HUD an toàn cho mobile.
- FoV enemy cone 90°–120°, tầm 6–10 tile; kiểm tra line-of-sight theo tường.
- Khu spawn và C có neon xanh vừa phải. D giảm sáng khi Drone alert; F giữ path đọc được bằng viền tím và mắt DS-088.
- Distortion chỉ khi DS-088 reveal; rung màn hình chỉ cho bước Golem để không gây mỏi thị giác.

### Luồng trigger

1. Scene `DungeonSession` tải config B12 và đặt spawn.
2. Bắt đầu KPI khi Scavenger bước qua cổng tiếp nhận.
3. Noise phát event từ Pickaxe/Vacuum/Run đúng thông số blueprint.
4. Enter room kích hoạt encounter một lần; object pool spawn enemy.
5. Alarm Drone khóa spawn thêm, gọi tối đa 2 quái và không tự lặp khi player ở trong phòng.
6. Terminal D mở cửa F (có thể mở theo biến thể); exit luôn dùng được.
7. Exit trigger gọi Results: 100% tài nguyên khi rút lui; nếu HP=0 theo blueprint thì xử lý mất 50% tài nguyên, trạng thái hiển thị “Bất tỉnh — Trừ lương”.

---

## 10. JSON cấu hình khởi tạo

Lưu thành `Assets/Resources/MapConfig/B12_ContainmentShift.json`. Enemy group dùng toạ độ tile, spawn theo trigger của phòng; `optional` đánh dấu encounter có thể tắt theo biến thể.

```json
{
  "id": "B12_ContainmentShift",
  "displayName": "Khu Thí Nghiệm B-12",
  "shiftName": "Lô thử nghiệm đã được nghiệm thu",
  "size": [32, 24],
  "tileSizePx": 32,
  "tileMeters": 1,
  "origin": "bottom-left",
  "playerSpawn": [2, 10],
  "heroSpawn": [16, 14],
  "heroSelection": ["SirIronclad", "LyraSparkblast", "Shade", "FatherMender", "Kragg"],
  "exitGate": [29, 22],
  "doors": [
    {"id":"Door_A_B","position":[6,10],"startsOpen":true},
    {"id":"Door_B_C","position":[11,14],"startsOpen":true},
    {"id":"Door_C_D","position":[22,14],"startsOpen":true},
    {"id":"Door_D_F","position":[27,17],"startsOpen":false,"openBy":"B12Terminal"},
    {"id":"Door_C_E","position":[17,17],"startsOpen":true}
  ],
  "enemyGroups": [
    {"id":"C_Watch","room":"Observation","trigger":"enter","enemies":[{"id":"DS001","position":[14,14],"count":1}]},
    {"id":"D_Incubator","room":"Incubator","trigger":"enter","enemies":[{"id":"DS001","position":[25,14],"count":2},{"id":"DS300","position":[27,12],"count":1}]},
    {"id":"E_Storage","room":"SampleStorage","trigger":"enter","enemies":[{"id":"DS047","position":[16,19],"count":1}]},
    {"id":"F_Quarantine","room":"Quarantine","trigger":"proximity_2","optional":true,"enemies":[{"id":"DS088","position":[26,20],"count":1}]},
    {"id":"F_HardVariant","room":"Quarantine","trigger":"enter","optional":true,"enemies":[{"id":"DS200","position":[28,14],"count":1}]}
  ],
  "oreNodes": [
    {"kind":"common","position":[3,8]},
    {"kind":"gold","position":[5,8]},
    {"kind":"common","position":[13,8]},
    {"kind":"common","position":[3,20]},
    {"kind":"gold","position":[5,20]}
  ],
  "crystalNodes": [[15,21],[18,3],[28,15]],
  "hideSpots": {
    "hazmatBarrels": [[5,3],[8,19],[26,12]],
    "dungeonCorpCrates": [[7,16],[16,10]]
  },
  "items": [{"id":"HealMaxMedkit","position":[16,12]}],
  "terminals": [
    {"id":"ShiftKPI","position":[4,10]},
    {"id":"B12Terminal","position":[27,4],"opens":"Door_D_F"},
    {"id":"DS088Log","position":[27,20]}
  ],
  "noise": {"minePerTick":25,"vacuumPerTick":5,"runPerTick":3,"decayPerSecond":5,"alertAt":100,"adjacentRoomPullChance":0.5},
  "enemyLimitPerRoom":8,
  "droneAlarmAdditionalEnemiesMax":2,
  "extractResourcesOnExit":1.0,
  "resourcesLostOnIncapacitated":0.5
}
```

---

## 11. Danh sách nghiệm thu map

- [ ] Đi từ spawn tới cổng bằng đường đi liên tục; flood-fill xác nhận không có tile walkable bị cô lập ngoài nhánh loot có chủ đích.
- [ ] Có thể bỏ qua E/F và vẫn rút lui.
- [ ] Người chơi hiểu node đào gây Noise trước encounter Drone.
- [ ] Mỗi phòng combat có tối đa 8 enemy, Drone không gọi vượt giới hạn.
- [ ] Scavenger không có attack damage; KOL mới đánh Golem.
- [ ] Hide spot chặn phát hiện theo stealth system và khóa tool khi đang ẩn.
- [ ] Acid pool tồn tại 3 giây sau khi Slime chết.
- [ ] Goblin lấy đúng một slot rồi bỏ chạy; loot trả lại nếu bắt lại.
- [ ] Shadow Lurker chỉ reveal trong 2 tile, có báo trước bằng distortion/whisper.
- [ ] Exit dùng thuật ngữ “Rút lui thành công”; HP=0 là “Bất tỉnh — Trừ lương”.
- [ ] Đã cắt sprite khỏi nền/chữ và kiểm tra pixel alpha trước khi đưa vào runtime.
- [ ] Brand palette, serial number, lời UI và hành vi KOL khớp Story Bible.

---

## 12. Nguồn thiết kế

- `TutorialDungeonMap.md`: nhịp trải nghiệm, điểm spawn, khai thác, hide spot, encounter KOL/quái, cổng rút lui và cách nghĩ theo tile.
- `StoryBible_DungeonScavenger.md`: bối cảnh B-12, DungeonCorp, nhân vật, quái, bảng màu, giọng UI và terminology canon.
- `DungeonScavenger_TechnicalBlueprint.md`: kích thước/định hướng Unity, noise, hide spot, FSM, giới hạn enemy, inventory, rút lui và kết quả ca.

Thiết kế này mở rộng B-12 theo lore đã có; không sửa tên, backstory hay cơ chế canon. Các thông số encounter và vị trí là đề xuất map cụ thể để đưa vào prototype.
