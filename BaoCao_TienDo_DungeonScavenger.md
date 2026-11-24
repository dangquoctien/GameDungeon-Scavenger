# Báo cáo quá trình phát triển game Dungeon Scavenger

**Ngày lập báo cáo:** 12/11/2026  
**Project:** `C:\My project`  
**Engine:** Unity 6.6.0f1  
**Phạm vi trọng tâm:** Map Level 3 `DarkCathedral_Catacombs`, điều khiển thợ mỏ, camera, nhân vật và quái.

## 1. Mục tiêu

Phát triển map Level 3 theo hướng hầm ngục nhà thờ tối tăm, nhìn 3D từ góc cao chếch để vẫn thấy chiều sâu và các chi tiết phòng. Map sử dụng nhân vật thợ mỏ, các sprite quái và boss đã cung cấp. Người chơi cần di chuyển, chiến đấu, dùng kỹ năng, tương tác với vật thể và chuyển đổi giữa đúng hai trang bị vũ khí.

## 2. Công việc đã triển khai

### Map và cấu trúc màn chơi

- Xây dựng nội dung Level 3 `DarkCathedral_Catacombs` theo cấu trúc nhiều phòng nối nhau, gồm các khu như Maintenance Crypt, Black Mirror Vestry, Graveyard Cloister, Ossuary, Reliquary Pit và Sarcophagus Gallery.
- Script màn chơi theo dõi việc người chơi đi vào vùng phòng để bắt đầu đợt quái. Tám phòng thường có hai đợt; phòng cuối kích hoạt boss sau khi các phòng thường được dọn sạch.
- Bổ sung cơ chế cắt tường của phòng đang chơi để camera nhìn rõ khu vực bên trong hơn.
- Bối cảnh sử dụng tông tối, nền đá và kiến trúc hầm mộ/nhà thờ. Map có vật cản đá, hành lang và các khu vực chiến đấu.

### Nhân vật thợ mỏ

- Dựng hình thợ mỏ 3D theo ảnh tham khảo: quần áo lao động, mũ bảo hộ có đèn, ba lô, ủng và cuốc.
- Thay mô hình ghép rời bằng một mesh skinned duy nhất, có xương cho đầu, tay và chân. Các hình khối dùng để tạo hình được gộp vào `SkinnedMeshRenderer`; vũ khí cầm tay được giữ riêng để có thể đổi trang bị.
- Sửa lỗi bind pose bằng cách tạo đầy đủ mảng ma trận trước khi gán vào mesh. Trước đó ma trận bằng 0 làm mesh bị co về gốc và nhân vật không hiển thị.
- Nhân vật có `CharacterController`; rig hỗ trợ nhịp bước, cử động tay khi đào/tấn công và hướng mặt theo hướng di chuyển.
- Chọn lại vị trí spawn ở khoảng trống phía tây nam phòng đầu vì vị trí cũ gần cụm đá basalt và dễ bị va chạm.

### Điều khiển, camera và HUD

- Bổ sung WASD, phím mũi tên và đọc trục `Horizontal/Vertical` của Input Manager cũ; HUD cũng có các nút giữ hướng di chuyển.
- Không tìm thấy điều kiện nhiệm vụ khóa di chuyển trong logic màn chơi; trạng thái `won` chỉ bật khi hoàn thành boss hoặc khi nhân vật thất bại.
- Gắn camera làm con của nhân vật, cố định góc nhìn 3D chếch từ trên xuống và giữ offset trong `LateUpdate` để camera theo người chơi.
- HUD hiển thị máu, số phòng đã dọn, số quái còn lại, nút kỹ năng, tương tác và hai ô vũ khí.

### Quái, vũ khí và tương tác

- Dùng sprite sheet được cung cấp cho slime, goblin, drone, shadow/shade và golem; chuyển sprite theo trạng thái hoạt động của từng loại.
- Tạo hiệu ứng hạt khi quái bị hạ và hiệu ứng màu riêng theo nhóm quái.
- Hai trang bị được thể hiện trong HUD là **Iron Pick** và **Arc Wand**; kỹ năng có thời gian hồi. Vũ khí và tương tác vẫn nằm trong cùng luồng điều khiển của map.
- Hỗ trợ tương tác với các đạo cụ gần nhân vật và khai thác một số điểm quặng có thể thu thập.

## 3. Kiểm chứng đã thực hiện

- Unity biên dịch các thay đổi gần nhất thành công, không có lỗi biên dịch.
- Trong Play Mode, đã xác nhận nhân vật có `CharacterController` và có một `SkinnedMeshRenderer` cho mesh thân.
- Kiểm tra trực tiếp bằng `CharacterController.Move`: nhân vật dịch chuyển được khoảng 0,3 đơn vị trong lần thử.
- Chụp Game View sau khi sửa bind pose; mô hình thợ mỏ hiển thị trong map cùng HUD và quái.
- Camera được xác nhận nằm trong hierarchy dưới nhân vật và bám theo transform của nhân vật.

## 4. Tệp chính

- `Assets/Scripts/DarkCathedral/DarkCathedralFloor3.cs` — logic map, spawn nhân vật/quái, điều khiển, camera và HUD.
- `Assets/Scripts/DarkCathedral/UnifiedMinerMeshBuilder.cs` — gộp hình thể thành mesh skinned thống nhất, gán xương và thêm chi tiết mặt nạ/mắt.

## 5. Trạng thái và việc cần tiếp tục

### Trạng thái hiện tại

Map Level 3 có luồng chơi runtime, nhân vật thợ mỏ 3D đã hiển thị và có thể dịch chuyển qua `CharacterController`. Các thay đổi đã biên dịch thành công. Nhân vật và một số đối tượng runtime được tạo khi vào Play Mode; đây chưa phải quy trình xuất prefab/model asset độc lập để dùng trực tiếp trong mọi scene.

### Việc nên hoàn thiện tiếp

1. Chạy thử bằng bàn phím và các nút HUD trên máy người chơi để xác nhận focus của Game View, giữ nút và nhả nút hoạt động ổn định.
2. Kiểm tra lối đi, va chạm và tầm nhìn của từng phòng; spawn mới nằm trong vùng trống nhưng cần playtest toàn tuyến.
3. Cân chỉnh tỷ lệ nhân vật/quái, độ sáng, bóng đổ và khoảng cách camera trong cửa sổ Game View thực tế.
4. Hoàn thiện hoạt ảnh chiến đấu/đào theo từng trạng thái và kiểm tra việc đổi giữa Iron Pick, Arc Wand.
5. Bổ sung lời thoại, ghi chú môi trường và mạch truyện cụ thể theo Story Bible; phần báo cáo này không coi toàn bộ lore là đã tích hợp xong.
6. Tạo prefab/model asset lưu được nếu cần tái sử dụng nhân vật ngoài quy trình spawn runtime hiện tại.
7. Chạy một lượt kiểm tra hoàn chỉnh từ spawn, các phòng thường, boss đến màn kết thúc trước khi coi Level 3 sẵn sàng phát hành.

## 6. Kết luận

Level 3 đã có nền tảng map hầm ngục 3D, camera bám nhân vật, HUD chiến đấu, quái theo phòng và nhân vật thợ mỏ dạng skinned mesh thống nhất. Lỗi bind pose khiến nhân vật biến mất đã được xử lý và chuyển động của `CharacterController` đã được xác nhận bằng kiểm tra runtime. Bước tiếp theo là playtest thao tác thực tế toàn màn, rà va chạm/tầm nhìn và hoàn thiện phần kể chuyện trước khi đánh giá map là bản hoàn chỉnh.

## 7. Phụ lục hình ảnh và bằng chứng

Ảnh dưới đây được chia thành **tư liệu đầu vào** và **ảnh chụp trong Unity** để người xem không nhầm ảnh ý tưởng với ảnh kết quả. Các ảnh đầu vào là tài liệu tham khảo do chủ dự án cung cấp; ảnh Game View ghi lại trạng thái runtime có HUD, nhân vật, quái và phòng map.

### 7.1. Ảnh trong Unity — Game View khi chạy

![Dark Cathedral Game View trong Play Mode — nhân vật, quái, phòng và HUD](</C:/My project/Assets/Temp/PlayerCameraFollowCheck.png>)

Ảnh này chứng minh map đã chạy trong Play Mode và có hiển thị HUD, quái trong phòng cùng nhân vật thợ mỏ. Đây là ảnh chụp giao diện game, không phải ảnh Scene View hay bản vẽ concept. Để chứng minh bản mesh thống nhất sau lần sửa bind pose, có thể chụp bổ sung màn hình Inspector đang chọn `UnifiedMinerMesh` và lưu cùng báo cáo.

### 7.2. Ảnh ý tưởng map do chủ dự án cung cấp

![Ý tưởng bố cục map nhiều phòng và lối nối](</C:/Users/Admin/AppData/Local/Temp/codex-clipboard-14cf1c4f-837c-466e-a327-a45d2ee8addd.png>)

![Ảnh Unity ban đầu trước khi chỉnh camera và model nhân vật](</C:/Users/Admin/AppData/Local/Temp/codex-clipboard-bf58a0ce-0469-4c8e-9c9f-9d474989ea1e.png>)

Ảnh sơ đồ đầu tiên là cơ sở tham khảo bố cục phòng. Ảnh Unity thứ hai ghi lại trạng thái làm việc ban đầu, trước khi đổi vị trí spawn và hoàn thiện model skinned; nó được đưa vào để thể hiện tiến trình, không phải ảnh kết quả cuối.

### 7.3. Ảnh tham khảo thợ mỏ và sprite gốc

![Tham khảo hình dáng thợ mỏ, trang bị và ba lô](</C:/Users/Admin/.gemini/antigravity/brain/a5e3dffe-1164-43be-8672-a274dbb3e225/image_85dc91bc.jpg>)

![Sprite sheet thợ mỏ dùng làm tư liệu nhân vật](</C:/Users/Admin/.gemini/antigravity/brain/a5e3dffe-1164-43be-8672-a274dbb3e225/scavenger_sprite_sheet_1793688560243.jpg>)

Hai ảnh này minh họa nguồn tạo hình: thợ mỏ đội mũ bảo hộ, mang ba lô và công cụ; sprite sheet cung cấp các trạng thái idle, walk, mining và hidden. Model 3D runtime được dựng lại theo hình dáng tham khảo, không phải ảnh sprite được đặt làm model 3D.

### 7.4. Sprite quái và boss gốc

![Sprite sheet slime, goblin thief và drone guard](</C:/Users/Admin/.gemini/antigravity/brain/a5e3dffe-1164-43be-8672-a274dbb3e225/dungeon_scavenger_enemy_spritesheet_1793688965360.jpg>)

![Sprite sheet Stone Golem và Shadow Lurker](</C:/Users/Admin/.gemini/antigravity/brain/a5e3dffe-1164-43be-8672-a274dbb3e225/boss_monsters_spritesheet_1793689091775.jpg>)

Các sprite sheet này là bằng chứng nguồn hình quái được đưa vào thiết kế. Chúng thể hiện nhiều trạng thái cho từng loại, ví dụ slime idle/death, goblin patrol/steal, drone patrol/alert, golem idle/attack và shade stealth/revealed.

### 7.5. Tài liệu thiết kế để đối chiếu

- [Story Bible Dungeon Scavenger](</C:/Users/Admin/.gemini/antigravity/brain/a5e3dffe-1164-43be-8672-a274dbb3e225/StoryBible_DungeonScavenger.md>) — đối chiếu bối cảnh và cốt truyện.
- [Tutorial Dungeon Map](</C:/Users/Admin/.gemini/antigravity/brain/a5e3dffe-1164-43be-8672-a274dbb3e225/TutorialDungeonMap.md>) — đối chiếu cấu trúc và nhịp mở màn map.
- [Technical Blueprint](</C:/Users/Admin/.gemini/antigravity/brain/a5e3dffe-1164-43be-8672-a274dbb3e225/DungeonScavenger_TechnicalBlueprint.md>) — đối chiếu yêu cầu kỹ thuật.

### 7.6. Tệp mã nguồn để đối chiếu

- [Logic map, điều khiển, camera, HUD và spawn quái](</C:/My project/Assets/Scripts/DarkCathedral/DarkCathedralFloor3.cs>)
- [Bộ dựng mesh skinned thống nhất cho thợ mỏ](</C:/My project/Assets/Scripts/DarkCathedral/UnifiedMinerMeshBuilder.cs>)

### 7.7. Danh sách bằng chứng nên lưu cho bản bàn giao

- Ảnh concept và sprite gốc: có trong các mục 7.2–7.4.
- Ảnh Game View có HUD: có ở mục 7.1; nên chụp thêm bản mới sau khi chạy phiên bản mesh cuối.
- Ảnh Hierarchy và Inspector của `UnifiedMinerMesh`, thể hiện `SkinnedMeshRenderer`, mesh và xương được gán.
- Video ngắn trong Play Mode: đi WASD/phím mũi tên, xác nhận camera đi theo, vung cuốc, đổi qua Arc Wand và dùng kỹ năng.
- Ảnh Console sau khi biên dịch thành công, không còn lỗi đỏ.
- Các script và tài liệu thiết kế ở mục 7.5–7.6 để đối chiếu yêu cầu với phần triển khai.

Ảnh Inspector và video input chưa có trong hồ sơ hiện tại, nên được ghi rõ là bằng chứng cần bổ sung; báo cáo không giả định đã quay hoặc lưu các tư liệu đó.
