# Dungeon Scavenger — hồ sơ điều tra B-12

## Mục tiêu thiết kế

Biến cốt truyện thành cuộc điều tra tùy chọn, gắn với quan sát, loot và khám phá phòng. Người chơi không cần dừng tuyến chính để đọc lore; không tìm được manh mối nào cũng không khóa cửa, boss, mở tầng hay kết thúc run.

Thiết kế bám Story Bible: DungeonCorp nuôi quái để tăng drama, Scavenger bị xem như lao động thay thế, tone châm biếm tối. Mạch “hai phía cùng nói dối” dùng hai nguồn đã có chỗ đứng trong canon: hồ sơ chính thức của DungeonCorp và lời khai của ca scavenger trước. Đối tượng là DS-088 — Shadow Lurker, quái vật DungeonCorp chưa thuần hóa hoàn toàn trong canon. Động cơ không ngang nhau: ca trước giấu nó còn sống khỏi đội thu hồi; tập đoàn xóa dấu vết để né trách nhiệm và giữ buổi phát.

## Mạch manh mối

| Tầng | Bằng chứng | Cách khám phá | Điều nó gợi ra |
|---|---|---|---|
| 1 | Bản tin ca làm | Tương tác với thiết bị/hồ sơ | DungeonCorp khẳng định khu cách ly đã niêm phong trước khi #4471 vào ca |
| 1 | Chốt cửa bị cắt | Tiến gần dấu tích để làm lộ ra, sau đó kiểm tra | Có người mở cửa sau thời điểm trên bản tin |
| 1 | Mặt sau thẻ chấm công | Loot/kiểm tra vật chứng | Ca trước thừa nhận DS-088 (Shadow Lurker) còn sống, trái với hồ sơ |
| 2 | Sổ điều phối hàng | Hồ sơ quản trị | Một chuyến hàng bị xóa khỏi bản công khai |
| 2 | Vết kéo qua lối nhánh | Quan sát trong nhánh phụ | Xe hàng đi vòng qua camera, có dịch nhầy và vết cào từ bên trong thùng |
| 2 | Băng ghi âm bị cắt | Tương tác với bộ đàm | Ca trước nói dối về việc chuyển mẫu vật; tiếng cào dừng sau khi thùng được mở |
| 3 | Bộ đệm lõi phản ứng | Đọc log hệ thống | Lệnh xóa được gửi sau tín hiệu cầu cứu |
| 3 | Danh sách cảnh phát | Tìm bản nháp của ca trước | Ca trước dùng đoạn quảng cáo để chuyển DS-088 qua lối bảo trì |
| 3 | Biên bản tiêu hủy DS-088 | Ghép hồ sơ với tín hiệu sinh học | Hồ sơ ghi đã thiêu hủy nhưng cảm biến vẫn phát hiện chuyển động sau đó |

## Phần thưởng và giới hạn

- Tìm đủ ba bằng chứng của một tầng sẽ làm lộ một hộc hàng bí mật một lần cho mỗi hồ sơ lưu; hộc hàng thưởng 12 Tinh Thể.
- Tìm đủ chín bằng chứng sẽ mở kết luận điều tra trong hồ sơ. Đây là phần kết lore tùy chọn, không thay thế kết thúc gameplay hiện tại.
- Manh mối chỉ có thể kiểm tra sau khi dọn sạch phòng. Dấu tích tự lộ khi tiến gần; các hồ sơ khác dùng tương tác F hoặc nút chạm đang có.
- Không thêm cổng, không thay đồ thị phòng, encounter, số phòng, boss gate hoặc điều kiện mở tầng.
- Tiến độ lưu bằng PlayerPrefs và tồn tại qua các run trên cùng máy.
- DS-088 không nói chuyện; trạng thái được kể bằng vết cào, dịch nhầy, tín hiệu sinh học và bản ghi bị cắt, đúng quy ước quái vật trong Story Bible.

## Tệp triển khai

- `Assets/Scripts/Story/LoreCaseFile.cs` — nội dung, thứ tự và lưu tiến độ.
- `Assets/Scripts/Story/LoreDiscoveryDirector.cs` — đặt manh mối vào phòng sau khi generator dựng xong.
- `Assets/Scripts/Story/LoreEvidenceInteractable.cs` — lộ dấu tích và dùng tương tác hiện có.
- `Assets/Scripts/Story/LoreCacheInteractable.cs` — hộc hàng thưởng tùy chọn.
- `Assets/Scripts/Story/LoreJournalUI.cs` — hồ sơ chạm/mở bằng O, tông đen và xanh DungeonCorp.

## Bản nháp nội dung cần chủ game duyệt

Đây là mạch đầu tiên để thử gameplay. Chưa thêm phe/tổ chức mới vào canon và không gán lời thoại cho quái. Có thể thay từng đoạn log mà không đổi hệ thống discovery.
