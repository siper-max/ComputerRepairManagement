
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel();

            var homNay = DateTime.Now;

            var dauThang = new DateTime(
                homNay.Year, homNay.Month, 1);

            var thangSau = dauThang.AddMonths(1);

            var dauNam = new DateTime(
                homNay.Year, 1, 1);

            var namSau = dauNam.AddYears(1);

            // THỐNG KÊ KHÁCH HÀNG

            model.TongKhachHang = await _context
                .Set<KhachHang>()
                .CountAsync();

            // THỐNG KÊ PHIẾU SỬA CHỮA

            var thongKePhieu = await _context
                .Set<PhieuSuaChua>()
                .AsNoTracking()
                .GroupBy(x => x.TrangThai)
                .Select(g => new
                {
                    TrangThai = g.Key,
                    SoLuong = g.Count()
                })
                .ToListAsync();

            int DemTrangThai(string trangThai)
            {
                return thongKePhieu
                    .FirstOrDefault(x =>
                        x.TrangThai == trangThai)
                    ?.SoLuong ?? 0;
            }

            model.TongPhieuSuaChua =
                thongKePhieu.Sum(x => x.SoLuong);

            model.MoiTiepNhan =
                DemTrangThai("Mới tiếp nhận");

            model.DangKiemTra =
                DemTrangThai("Đang kiểm tra");

            model.ChoXacNhan =
                DemTrangThai("Chờ xác nhận");

            model.DangSuaChua =
                DemTrangThai("Đang sửa chữa");

            model.DaHoanThanh =
                DemTrangThai("Đã hoàn thành");

            model.DaTraMay =
                DemTrangThai("Đã trả máy");

            model.DaHuy =
                DemTrangThai("Đã hủy");

            // DỮ LIỆU BIỂU ĐỒ TRẠNG THÁI

            model.TrangThaiLabels = new List<string>
            {
                "Mới tiếp nhận",
                "Đang kiểm tra",
                "Chờ xác nhận",
                "Đang sửa chữa",
                "Đã hoàn thành",
                "Đã trả máy",
                "Đã hủy"
            };

            model.SoLuongTheoTrangThai =
                model.TrangThaiLabels
                    .Select(DemTrangThai)
                    .ToList();

            // THỐNG KÊ HÓA ĐƠN VÀ DOANH THU

            var hoaDons = _context
                .Set<HoaDon>()
                .AsNoTracking();

            model.TongHoaDon =
                await hoaDons.CountAsync();

            model.TongDoanhThu =
                await hoaDons.SumAsync(x =>
                    (decimal?)x.TongTien) ?? 0;

            model.DoanhThuThangNay =
                await hoaDons
                    .Where(x =>
                        x.NgayLap >= dauThang &&
                        x.NgayLap < thangSau)
                    .SumAsync(x =>
                        (decimal?)x.TongTien) ?? 0;

            // DOANH THU THEO 12 THÁNG TRONG NĂM

            var doanhThuThangs = await hoaDons
                .Where(x =>
                    x.NgayLap >= dauNam &&
                    x.NgayLap < namSau)
                .GroupBy(x => x.NgayLap.Month)
                .Select(g => new
                {
                    Thang = g.Key,
                    DoanhThu = g.Sum(x => x.TongTien)
                })
                .ToListAsync();

            for (int thang = 1; thang <= 12; thang++)
            {
                model.ThangLabels.Add(
                    "T" + thang);

                decimal doanhThu = doanhThuThangs
                    .FirstOrDefault(x =>
                        x.Thang == thang)
                    ?.DoanhThu ?? 0;

                model.DoanhThuTheoThang.Add(
                    doanhThu);
            }

            // THỐNG KÊ LINH KIỆN

            var linhKiens = _context
                .Set<LinhKien>()
                .AsNoTracking()
                .Where(x => x.HoatDong);

            model.TongLinhKien =
                await linhKiens.CountAsync();

            model.LinhKienSapHet =
                await linhKiens.CountAsync(x =>
                    x.SoLuongTon <= 5);

            model.DanhSachSapHet = await linhKiens
                .Where(x => x.SoLuongTon <= 5)
                .OrderBy(x => x.SoLuongTon)
                .ThenBy(x => x.Id)
                .Take(5)
                .ToListAsync();

            // 5 PHIẾU SỬA CHỮA GẦN ĐÂY

            model.PhieuGanDay = await
                (from p in _context
                    .Set<PhieuSuaChua>()
                    .AsNoTracking()

                 join t in _context.Set<ThietBi>()
                    on p.ThietBiId equals t.Id

                 join k in _context.Set<KhachHang>()
                    on t.KhachHangId equals k.Id

                 orderby p.NgayTiepNhan descending,
                         p.Id descending

                 select new PhieuSuaChuaViewModel
                 {
                     Id = p.Id,
                     MaPhieu = p.MaPhieu,
                     HoTen = k.HoTen,
                     SoDienThoai = k.SoDienThoai,
                     TenThietBi = t.TenThietBi,
                     MoTaLoi = p.MoTaLoi,
                     TrangThai = p.TrangThai,
                     NgayTiepNhan = p.NgayTiepNhan
                 })
                 .Take(5)
                 .ToListAsync();

            ViewBag.NamThongKe = homNay.Year;

            return View(model);
        }
    }
}
