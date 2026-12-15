
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Models
{
    public class DashboardViewModel
    {
        public int TongKhachHang { get; set; }

        public int TongPhieuSuaChua { get; set; }

        public int MoiTiepNhan { get; set; }

        public int DangKiemTra { get; set; }

        public int ChoXacNhan { get; set; }

        public int DangSuaChua { get; set; }

        public int DaHoanThanh { get; set; }

        public int DaTraMay { get; set; }

        public int DaHuy { get; set; }

        public int TongHoaDon { get; set; }

        public int TongLinhKien { get; set; }

        public int LinhKienSapHet { get; set; }

        public decimal TongDoanhThu { get; set; }

        public decimal DoanhThuThangNay { get; set; }

        public List<string> ThangLabels { get; set; }
            = new();

        public List<decimal> DoanhThuTheoThang { get; set; }
            = new();

        public List<string> TrangThaiLabels { get; set; }
            = new();

        public List<int> SoLuongTheoTrangThai { get; set; }
            = new();

        public List<LinhKien> DanhSachSapHet { get; set; }
            = new();

        public List<PhieuSuaChuaViewModel> PhieuGanDay
        { get; set; } = new();
    }
}
