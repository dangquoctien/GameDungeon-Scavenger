# TÀI LIỆU THIẾT KẾ TRÒ CHƠI (GAME DESIGN DOCUMENT)
# DỰ ÁN: DUNGEON CLEANER (CHIẾN TRƯỜNG LAO CÔNG NGẦM)

---

## PHẦN 1: Ý TƯỞNG CỐT LÕI & CỐT TRUYỆN (NARRATIVE & THEME)

### 1.1. Bối cảnh & Chủ đề (Theme & Dystopian Satire)
* **Thể loại**: 2D/2.5D Top-Down Roguelite Action Dungeon Crawler kết hợp cơ chế Sinh tồn & Dọn dẹp (Survival & Cleanup).
* **Phong cách**: Cyberpunk công nghiệp pha trộn Dystopia u tối, mang tính châm biếm sâu sắc về sự bóc lột của chủ nghĩa tư bản (**Tập đoàn KAM**) và ngành công nghiệp giải trí Livestream ảo tưởng, nơi sinh mạng con người và quái vật chỉ là công cụ câu view tài trợ.
* **Cốt truyện**:
  * Tập đoàn KAM tổ chức các buổi "Livestream Chinh Phạt Hầm Ngục" với các KOLs/Streamers (chiến binh AI tự hành được trang bị vũ trang hào nhoáng) đi trước càn quét quái vật để câu lượt theo dõi, nhận tiền donate và quảng bá thương hiệu.
  * Khi buổi phát sóng kết thúc, hiện trường để lại là đống đổ nát hỗn loạn: quái vật biến dị sót lại, các vũng dịch độc sinh học (Bio-Waste/Blood Stain) ngập sàn, đạn lạc và bẫy xung điện rải khắp nơi.
  * **Người chơi vào vai Cleaner #404 (Lao công chiến trường)**: Thuộc tầng lớp đáy cùng xã hội, bị ràng buộc bởi bản hợp đồng lao động bất tận.
  * **Nhiệm vụ tối thượng**: Vừa chiến đấu sinh tồn giữa làn đạn, vừa quét dọn sạch rác thải sinh học để đạt chỉ tiêu **KPI**, thu thập Tinh thể Năng lượng, và đột nhập vào tầng sâu nhất — **Lõi Lò Phản Ứng (CMS CORE v4.04)** để đánh sập quyền quản trị hệ thống, thu hồi USB chứa dữ liệu mật vạch trần tội ác của Tập đoàn KAM ra toàn mạng và giải thoát bản thân khỏi hợp đồng bóc lột!

---

## PHẦN 2: HỆ THỐNG NHÂN VẬT & CƠ CHẾ CHIẾN ĐẤU (CHARACTERS & COMBAT)

### 2.1. Bộ chỉ số cơ bản (Soul Knight Core Stats)
* **Máu (Health - HP)**: Máu thực tế của nhân vật. Khi tụt về 0, nhân vật gục ngã và hợp đồng bị chấm dứt ("TERMINATED: CONTRACT REVOKED").
* **Giáp năng lượng (Shield / Armor)**: Lớp khiên bảo hộ lao động hấp thụ 100% sát thương trước khi chạm vào máu. **Tự động phục hồi** sau 4 giây không nhận sát thương.
* **Năng lượng (Energy / Battery)**: Tiêu hao khi xả đạn vũ khí hạng nặng. Hồi lại khi dọn rác, nhặt pin năng lượng từ quái hoặc thùng đồ.

### 2.2. Bốn Archetype Nhân vật (Classes)
1. **Knight (Đội trưởng cơ động)**:
   * *Kỹ năng*: **Dual Wield (Song Thủ)** — Nhân bản vũ khí đang cầm trong 5 giây, xả gấp đôi lượng đạn. Hạ quái tăng thêm thời gian kích hoạt.
2. **Rogue (Chuyên viên luồn lách)**:
   * *Kỹ năng*: **Combat Roll (Nhào lộn)** — Lướt nhanh qua tầm đạn, nhận trạng thái bất tử (i-frame) trong 0.5 giây.
3. **Witch (Kỹ sư năng lượng)**:
   * *Kỹ năng*: **Chain Lightning (Phóng sét chuỗi)** — Giật điện lan truyền qua tối đa 5 mục tiêu gần nhất, gây sát thương diện rộng tức thì.
4. **Assassin (Thợ săn bóng đêm)**:
   * *Kỹ năng*: **Shadow Dash & Slash (Chém lướt ám sát)** — Tăng tốc độ chạy, miễn nhiễm sát thương và tung nhát chém chí mạng. Nếu tiêu diệt được mục tiêu, kỹ năng được **lập tức hồi chiêu (Reset Cooldown)**.

---

## PHẦN 3: CƠ CHẾ DỌN DẸP & HỆ THỐNG KPI (CLEANUP & PROGRESSION)

### 3.1. Bãi rác sinh học (Bio-Waste & Blood Stains)
* Quái vật khi bị tiêu diệt hoặc các phòng mới mở đều có các vũng rác sinh học phát sáng neon xanh lá trên sàn.
* **Tương tác dọn dẹp**:
  * Người chơi có thể chém kiếm, bắn đạn hoặc bước trực tiếp qua bãi rác để quét dọn.
  * Khi dọn sạch: Phát hiệu ứng ánh sáng lấp lánh (Clean Sparkle), âm thanh `CleanWaste`, cộng ngay **+20 điểm KPI**, **+1 Xu**, và phục hồi năng lượng.
* **Mục tiêu KPI**: Điểm KPI được tính vào tổng kết ca làm, quyết định xếp hạng thưởng và lưu giữ kỷ lục cá nhân cao nhất tại Sảnh.

### 3.2. Hệ thống vũ khí & Độ bền VIP
* **Vũ khí cơ bản**: Bad Pistol, Knight's Broadsword (cận chiến chém phá đạn đối phương).
* **Vũ khí công nghệ**:
  * *BowPlus*: Cung năng lượng tích lực (Hold để charge tăng sát thương và tỉ lệ chí mạng).
  * *Blowpipe*: Ống thổi phi tiêu độc, đòn chí mạng tạo vũng độc làm chậm và gây sát thương theo thời gian.
  * *Bomber*: Súng phóng bom gia tốc bắn càng lâu tốc độ càng nhanh, đạt đỉnh điểm bắn chùm đạn nổ diện rộng.
  * *Broom*: Chổi quét điện tử bắn đạn cầu vồng xuyên thấu quái.

---

## PHẦN 4: THIẾT KẾ MÀN CHƠI & BẪY MÔI TRƯỜNG (LEVEL & HAZARDS)

### 4.1. Không gian & Bố cục 9 Phòng (The 9 Chambers)
* **Góc nhìn mở rộng**: Camera Orthographic Size được nâng lên **7.5**, tạo tầm quan sát rộng rãi, thoáng đãng, dễ dàng né tránh đạn và bẫy.
* **Phòng 1 - 8 (Chiến trường hỗn loạn)**:
  * Cửa khóa tự động khi người chơi bước vào, quái vật xuất hiện theo đợt (Waves).
  * Dọn xong đợt quái: Mở cửa sang phòng kế tiếp và hiển thị bảng chọn **1 trong 3 nâng cấp Roguelite**.
* **Phòng 9 (Lõi CMS CORE v4.04)**:
  * Trùm tối thượng với 3 pha chuyển tiếp:
    * *Pha 1*: Xả đạn vòng hoa 360 độ và gọi đệ tử.
    * *Pha 2*: Kích hoạt tia Laser quét tầm nhiệt sát thương cực lớn.
    * *Pha 3*: Tăng tốc nhịp độ bắn cuồng nộ và triệu hồi quái tinh anh bảo vệ.

### 4.2. Cạm bẫy & Vật phẩm tương tác
1. **Pulse Trap (Bẫy xung điện)**: Đèn chuyển từ xanh an toàn $\rightarrow$ hổ phách nhấp nháy 1.1s $\rightarrow$ đỏ phóng điện gây sát thương cả người chơi lẫn quái vật.
2. **Explosive Barrel (Thùng nổ công nghiệp)**: Bắn trúng sẽ kích hoạt kíp nổ đếm ngược 0.75s, phát nổ diện rộng phá hủy quái và kích nổ dây chuyền các thùng lân cận.
3. **Mystery Box (Hộp bí ẩn phế liệu)**: Mở miễn phí sau khi dọn phòng: xác suất nhận máu, xu, nâng cấp vũ khí, hoặc kích hoạt phục kích quái nhận thêm thưởng lớn.
4. **Recovery Station (Trạm nạp bảo hộ)**: Sử dụng 10 xu để hồi 2 máu và 30 năng lượng khi cạn kiệt tài nguyên.

---

## PHẦN 5: ÂM THANH & CẢM GIÁC ĐÁNH (AUDIO & GAME FEEL)

* **Âm thanh chất lượng cao (WAV Integration)**: Tích hợp đầy đủ BGM nhạc nền dồn dập, tiếng vung kiếm (`Melee0.wav`), tiếng bắn súng (`Range.wav`), tiếng trúng đòn (`Hit0.wav`), tiếng tử trận (`Dead.wav`), tiếng lên cấp (`LevelUp.wav`) và tiếng chiến thắng giải phóng hợp đồng (`Win.wav`).
* **Hit-Stop Micro Pause**: Khi tung đòn chí mạng hoặc chém trúng quái, game khựng hình 0.04s (`Time.timeScale = 0.05`), mang lại cảm giác chém "ngập thịt" sắc bén.
* **Camera Shake đa cấp**: Rung màn hình chân thực tương ứng với từng vụ nổ, đòn đánh và sát thương nhận vào.
