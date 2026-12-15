
namespace ComputerRepairManagement.Models
{
    public class PhieuSuaChuaViewModel
    {
        public int Id { get; set; }

        public string MaPhieu { get; set; } = "";

        public string HoTen { get; set; } = "";

        public string SoDienThoai { get; set; } = "";

        public string TenThietBi { get; set; } = "";

        public string MoTaLoi { get; set; } = "";

        public string TrangThai { get; set; } = "";

        public DateTime NgayTiepNhan { get; set; }

        public static readonly string[] TrangThais =
        {
            "Mới tiếp nhận",
            "Đang kiểm tra",
            "Chờ xác nhận",
            "Đang sửa chữa",
            "Đã hoàn thành",
            "Đã trả máy",
            "Đã hủy"
        };
    }
}
