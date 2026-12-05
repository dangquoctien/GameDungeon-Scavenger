using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonCleaner.Story
{
    public enum LoreEvidenceStyle
    {
        FieldTrace,
        CorporateRecord,
        ShiftRecording
    }

    [Serializable]
    public sealed class LoreEvidenceRecord
    {
        public readonly string id;
        public readonly int floor;
        public readonly int roomIndex;
        public readonly LoreEvidenceStyle style;
        public readonly string title;
        public readonly string source;
        public readonly string text;
        public readonly string connection;

        public LoreEvidenceRecord(string id, int floor, int roomIndex, LoreEvidenceStyle style,
            string title, string source, string text, string connection)
        {
            this.id = id;
            this.floor = floor;
            this.roomIndex = roomIndex;
            this.style = style;
            this.title = title;
            this.source = source;
            this.text = text;
            this.connection = connection;
        }
    }

    /// <summary>
    /// First authored case file for the three-floor run. DS-088 is the Shadow Lurker
    /// from the Story Bible. DungeonCorp's public account and the previous shift's
    /// account both omit facts, but for very different reasons.
    /// </summary>
    public static class LoreCaseFile
    {
        private const string FoundPrefix = "dc.case.found.";
        private const string CachePrefix = "dc.case.cache.";

        private static readonly LoreEvidenceRecord[] records =
        {
            new LoreEvidenceRecord("F1_CORP", 1, 2, LoreEvidenceStyle.CorporateRecord,
                "BẢN TIN CA LÀM", "DungeonCorp • Phát hành nội bộ",
                "“Không có mẫu vật sống nào được vận chuyển trong ca vệ sinh. Mọi buồng chứa đã được niêm phong trước khi Nhân Viên #4471 vào ca.”\n\nBản tin có dấu giờ 04:06. Ca làm của bạn bắt đầu lúc 04:20.",
                "Nếu mọi buồng đã niêm phong, vì sao lớp bụi trên chốt cửa bị gạt từ phía trong?"),
            new LoreEvidenceRecord("F1_TRACE", 1, 5, LoreEvidenceStyle.FieldTrace,
                "CHỐT CỬA BỊ CẮT", "Dấu vết tại hiện trường",
                "Vết cắt còn sáng màu, không có lớp bụi phủ. Mảnh sơn xanh trên lưỡi cắt trùng với sơn niêm phong DungeonCorp. Có ai đó mở lối này sau giờ niêm phong ghi trong bản tin.",
                "Dấu cắt chứng minh cửa đã mở. Tấm thẻ bên cạnh hé lộ ai muốn giấu chuyện đó."),
            new LoreEvidenceRecord("F1_SHIFT", 1, 8, LoreEvidenceStyle.ShiftRecording,
                "MẶT SAU THẺ CHẤM CÔNG", "Ca scavenger trước • Ghi tay",
                "“Chúng tôi đã mở chốt. Mẫu DS-088 còn sống sau lớp kính. Báo cáo ghi hành lang trống để Đội Tuân Thủ không tìm thấy nó. Đừng xóa dòng này.”\n\nNét chữ dừng đột ngột; mặt trước của thẻ ghi “không phát hiện mẫu vật”.",
                "Ca trước đã nói dối về việc vào khu cách ly. Họ đang che giấu một con quái vật thí nghiệm còn sống."),

            new LoreEvidenceRecord("F2_CORP", 2, 2, LoreEvidenceStyle.CorporateRecord,
                "SỔ ĐIỀU PHỐI HÀNG", "DungeonCorp • Tuyến vận chuyển B-12",
                "Phiếu công khai ghi xe hàng rỗng rời khu cách ly lúc 03:12. Bản sao nhiệt còn lưu một dòng bị xóa: “1 thùng mẫu DS-088 • chuyển theo lối dịch vụ”. Người duyệt là tài khoản quản lý, không phải nhân viên kho.",
                "DungeonCorp giấu chuyến hàng. Nhưng ca trước cũng khai rằng họ chưa từng dùng lối dịch vụ."),
            new LoreEvidenceRecord("F2_TRACE", 2, 5, LoreEvidenceStyle.FieldTrace,
                "VẾT KÉO QUA LỐI NHÁNH", "Dấu vết tại hiện trường",
                "Vết bánh xe tránh camera, đi qua một phòng nhánh rồi vòng khỏi khu cách ly. Trên kim loại còn dịch nhầy khô cùng vết cào từ bên trong thùng — không phải vết giày người.",
                "Lối nhánh nối chuyến hàng bị xóa với lời khai của ca trước. Thứ họ đưa ra ngoài vẫn còn sống."),
            new LoreEvidenceRecord("F2_SHIFT", 2, 7, LoreEvidenceStyle.ShiftRecording,
                "BĂNG GHI ÂM BỊ CẮT", "Ca scavenger trước • Bộ đàm hỏng",
                "“Chúng tôi không chuyển mẫu vật. Chỉ có quặng trong xe.”\n\nÂm thanh bị ngắt. Sau tiếng nhiễu là ba tiếng cào yếu dần từ trong thùng, rồi tiếng khóa được mở. Đoạn này không có trong bản tường trình chính thức của ca.",
                "Lời khai của họ là dối trá. Nhưng họ mở thùng thay vì giao sinh vật lại cho đội thu hồi."),

            new LoreEvidenceRecord("F3_CORP", 3, 2, LoreEvidenceStyle.CorporateRecord,
                "BỘ ĐỆM LÕI PHẢN ỨNG", "DungeonCorp • Quyền quản trị",
                "Lệnh “PURGE / XÓA BẢN GHI” được gửi lúc 03:19, sau khi cảm biến ghi nhận tín hiệu cầu cứu. Tài khoản phát lệnh thuộc cấp quản lý. Dòng giải trình sau đó gọi sự cố là “tự phát, không thể dự đoán”.",
                "Lệnh xóa được gửi sau tiếng cầu cứu. Ai đã cắt tiếng cầu cứu khỏi buổi phát trực tiếp?"),
            new LoreEvidenceRecord("F3_SHIFT", 3, 7, LoreEvidenceStyle.ShiftRecording,
                "DANH SÁCH CẢNH PHÁT", "Ca scavenger trước • Bản nháp",
                "Một đoạn 47 giây bị cắt khỏi lịch phát. Ghi chú bên lề: “Khung hình cho thấy DS-088 còn cử động. Chuyển nó qua lối bảo trì trong lúc camera phát cảnh quảng cáo. Báo cáo sẽ ghi không phát hiện mẫu.”",
                "Ca trước đã giấu sinh vật khỏi đội thu hồi. Lệnh xóa của DungeonCorp đến sau khi cảm biến bắt được tín hiệu cầu cứu."),
            new LoreEvidenceRecord("F3_DISPOSAL", 3, 10, LoreEvidenceStyle.CorporateRecord,
                "BIÊN BẢN TIÊU HỦY DS-088", "DungeonCorp • Tuân Thủ & Kiểm Soát",
                "Hồ sơ ghi DS-088 đã bị thiêu hủy lúc 03:30; khối lượng tro thu được: 0.0 kg. Cảm biến sinh học ở cửa dịch vụ lại ghi nhịp chuyển động lúc 03:41. Trạng thái hồ sơ: “Đóng sự cố. Không cần điều tra thêm.”",
                "Ca trước đã đưa một sinh vật sống ra ngoài. DungeonCorp biết nó chưa bị tiêu hủy, nhưng vẫn đóng hồ sơ để giữ buổi phát và tránh trách nhiệm. Tín hiệu sau cửa dịch vụ đi đâu vẫn chưa rõ.")
        };

        public static int TotalCount => records.Length;
        public static int FoundCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < records.Length; i++) if (IsFound(records[i].id)) count++;
                return count;
            }
        }
        public static bool FullCaseUnlocked => FoundCount == records.Length;

        public static LoreEvidenceRecord Get(string id)
        {
            for (int i = 0; i < records.Length; i++)
                if (records[i].id == id) return records[i];
            return null;
        }

        public static List<LoreEvidenceRecord> ForFloor(int floor)
        {
            var result = new List<LoreEvidenceRecord>();
            for (int i = 0; i < records.Length; i++) if (records[i].floor == floor) result.Add(records[i]);
            return result;
        }

        public static bool IsFound(string id) => PlayerPrefs.GetInt(FoundPrefix + id, 0) == 1;

        public static bool RecordFound(string id)
        {
            if (Get(id) == null || IsFound(id)) return false;
            PlayerPrefs.SetInt(FoundPrefix + id, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static bool FloorSetComplete(int floor)
        {
            var floorRecords = ForFloor(floor);
            if (floorRecords.Count == 0) return false;
            for (int i = 0; i < floorRecords.Count; i++) if (!IsFound(floorRecords[i].id)) return false;
            return true;
        }

        public static bool CacheClaimed(int floor) => PlayerPrefs.GetInt(CachePrefix + floor, 0) == 1;

        public static bool ClaimCache(int floor)
        {
            if (!FloorSetComplete(floor) || CacheClaimed(floor)) return false;
            PlayerPrefs.SetInt(CachePrefix + floor, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
