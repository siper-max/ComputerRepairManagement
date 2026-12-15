
using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class HoaDonsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HoaDonsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // DANH SÁCH HÓA ĐƠN
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchString, int page = 1)
        {
            const int pageSize = 10;

            var query = _context.Set<HoaDon>()
                .AsNoTracking()
                .AsQueryable();

            searchString = searchString?.Trim();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(x =>
                    x.MaHoaDon.Contains(searchString) ||
                    x.HoTenKhachHang.Contains(searchString) ||
                    x.SoDienThoai.StartsWith(searchString) ||
                    x.PhieuSuaChua.MaPhieu.Contains(searchString));
            }

            int totalRecords = await query.CountAsync();

            int totalPages = Math.Max(1,
                (int)Math.Ceiling(
                    totalRecords / (double)pageSize));

            page = Math.Clamp(page, 1, totalPages);

            var danhSach = await query
                .Include(x => x.PhieuSuaChua)
                .OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRecords = totalRecords;

            return View(danhSach);
        }

        // KIỂM TRA BÁO GIÁ VÀ CHI PHÍ THỰC TẾ
        private async Task<BaoGia?> LayBaoGiaAsync(
            PhieuSuaChua phieu)
        {
            var baoGias = await _context.Set<BaoGia>()
                .AsNoTracking()
                .Include(x => x.ChiTietBaoGia)
                .Where(x =>
                    x.PhieuSuaChuaId == phieu.Id &&
                    x.TrangThai == "Đồng ý")
                .Take(2)
                .ToListAsync();

            if (baoGias.Count != 1 ||
                !baoGias[0].ChiTietBaoGia.Any() ||
                !phieu.ChiPhiThucTe.HasValue ||
                phieu.ChiPhiThucTe.Value < 0)
            {
                return null;
            }

            decimal tongTien = baoGias[0]
                .ChiTietBaoGia.Sum(x =>
                    x.SoLuongThucTe * x.DonGia);

            if (tongTien != phieu.ChiPhiThucTe.Value)
            {
                return null;
            }

            return baoGias[0];
        }

        // XEM TRƯỚC HÓA ĐƠN
        [HttpGet]
        public async Task<IActionResult> LapHoaDon(
            int phieuSuaChuaId)
        {
            var hoaDonCu = await _context.Set<HoaDon>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.PhieuSuaChuaId == phieuSuaChuaId);

            if (hoaDonCu != null)
            {
                return RedirectToAction(
                    nameof(ChiTiet),
                    new { id = hoaDonCu.Id });
            }

            var phieu = await _context.Set<PhieuSuaChua>()
                .AsNoTracking()
                .Include(x => x.ThietBi)
                .FirstOrDefaultAsync(x =>
                    x.Id == phieuSuaChuaId);

            if (phieu == null)
            {
                return NotFound();
            }

            if (phieu.TrangThai != "Đã hoàn thành" ||
                phieu.DaThanhToan ||
                !phieu.NgayHoanThanh.HasValue ||
                phieu.NgayThanhToan.HasValue ||
                phieu.NgayTraMay.HasValue)
            {
                TempData["Error"] =
                    "Phiếu chưa đủ điều kiện lập hóa đơn.";

                return RedirectToAction(
                    "Index", "PhieuSuaChuas");
            }

            var baoGia = await LayBaoGiaAsync(phieu);

            if (baoGia == null)
            {
                TempData["Error"] =
                    "Dữ liệu chi phí thực tế không hợp lệ.";

                return RedirectToAction(
                    "Index", "PhieuSuaChuas");
            }

            var khachHang = await _context.Set<KhachHang>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == phieu.ThietBi.KhachHangId);

            if (khachHang == null)
            {
                return NotFound();
            }

            ViewBag.BaoGia = baoGia;

            var hoaDon = new HoaDon
            {
                PhieuSuaChuaId = phieu.Id,
                PhieuSuaChua = phieu,

                HoTenKhachHang = khachHang.HoTen,
                SoDienThoai = khachHang.SoDienThoai,
                TenThietBi = phieu.ThietBi.TenThietBi,

                TongTien = phieu.ChiPhiThucTe.Value,
                NgayLap = DateTime.Now
            };

            return View(hoaDon);
        }

        // LƯU HÓA ĐƠN VÀ XÁC NHẬN TRẢ MÁY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LapHoaDon(
            int phieuSuaChuaId, bool daNhanTien)
        {
            IActionResult BaoLoi(string message)
            {
                TempData["Error"] = message;

                return RedirectToAction(
                    nameof(LapHoaDon),
                    new { phieuSuaChuaId });
            }

            if (!ModelState.IsValid || !daNhanTien)
            {
                return BaoLoi(
                    "Vui lòng xác nhận đã nhận đủ tiền " +
                    "và bàn giao máy cho khách hàng.");
            }

            string? taiKhoanClaim = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(taiKhoanClaim,
                out int taiKhoanId))
            {
                return Forbid();
            }

            try
            {
                await using var transaction =
                    await _context.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                bool taiKhoanHopLe = await _context
                    .Set<TaiKhoan>()
                    .AnyAsync(x =>
                        x.Id == taiKhoanId &&
                        x.HoatDong);

                if (!taiKhoanHopLe)
                {
                    return Forbid();
                }

                var hoaDonCu = await _context.Set<HoaDon>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.PhieuSuaChuaId == phieuSuaChuaId);

                if (hoaDonCu != null)
                {
                    return RedirectToAction(
                        nameof(ChiTiet),
                        new { id = hoaDonCu.Id });
                }

                var phieu = await _context
                    .Set<PhieuSuaChua>()
                    .AsNoTracking()
                    .Include(x => x.ThietBi)
                    .FirstOrDefaultAsync(x =>
                        x.Id == phieuSuaChuaId);

                if (phieu == null)
                {
                    return NotFound();
                }

                if (phieu.TrangThai != "Đã hoàn thành" ||
                    phieu.DaThanhToan ||
                    !phieu.NgayHoanThanh.HasValue ||
                    phieu.NgayThanhToan.HasValue ||
                    phieu.NgayTraMay.HasValue)
                {
                    return BaoLoi(
                        "Phiếu chưa đủ điều kiện lập hóa đơn.");
                }

                var baoGia = await LayBaoGiaAsync(phieu);

                if (baoGia == null)
                {
                    return BaoLoi(
                        "Chi phí sửa chữa không hợp lệ.");
                }

                var khachHang = await _context
                    .Set<KhachHang>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.Id == phieu.ThietBi.KhachHangId);

                if (khachHang == null)
                {
                    return NotFound();
                }

                decimal tongTien =
                    phieu.ChiPhiThucTe.Value;

                var thoiDiem = DateTime.Now;

                // Cập nhật phiếu có điều kiện
                int affected = await _context
                    .Set<PhieuSuaChua>()
                    .Where(x =>
                        x.Id == phieu.Id &&
                        x.TrangThai == "Đã hoàn thành" &&
                        !x.DaThanhToan &&
                        x.NgayHoanThanh != null &&
                        x.NgayThanhToan == null &&
                        x.NgayTraMay == null &&
                        x.ChiPhiThucTe == tongTien)
                    .ExecuteUpdateAsync(setters => setters

                        .SetProperty(
                            x => x.TrangThai,
                            "Đã trả máy")

                        .SetProperty(
                            x => x.DaThanhToan,
                            true)

                        .SetProperty(
                            x => x.NgayThanhToan,
                            (DateTime?)thoiDiem)

                        .SetProperty(
                            x => x.NgayTraMay,
                            (DateTime?)thoiDiem));

                if (affected != 1)
                {
                    return BaoLoi(
                        "Phiếu đã được xử lý " +
                        "hoặc dữ liệu đã thay đổi.");
                }

                // Tạo hóa đơn mới
                var hoaDon = new HoaDon
                {
                    MaHoaDon = "HD-" +
                        Guid.NewGuid().ToString("N")
                        .Substring(0, 12)
                        .ToUpperInvariant(),

                    PhieuSuaChuaId = phieu.Id,

                    HoTenKhachHang = khachHang.HoTen,

                    SoDienThoai = khachHang.SoDienThoai,

                    TenThietBi = phieu.ThietBi.TenThietBi,

                    TongTien = tongTien,

                    NgayLap = thoiDiem,

                    TaiKhoanId = taiKhoanId
                };

                _context.Add(hoaDon);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] =
                    "Lập hóa đơn thành công. " +
                    "Đã xác nhận trả máy cho khách hàng.";

                return RedirectToAction(
                    nameof(ChiTiet),
                    new { id = hoaDon.Id });
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is System.Data.Common.DbException)
            {
                return BaoLoi(
                    "Không thể lập hóa đơn. " +
                    "Vui lòng kiểm tra và thử lại.");
            }
        }

        // XEM VÀ IN LẠI HÓA ĐƠN
        [HttpGet]
        public async Task<IActionResult> ChiTiet(int id)
        {
            var hoaDon = await _context.Set<HoaDon>()
                .AsNoTracking()
                .Include(x => x.PhieuSuaChua)
                .Include(x => x.TaiKhoan)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (hoaDon == null)
            {
                return NotFound();
            }

            var baoGia = await LayBaoGiaAsync(
                hoaDon.PhieuSuaChua);

            if (baoGia == null ||
                hoaDon.TongTien !=
                    hoaDon.PhieuSuaChua.ChiPhiThucTe)
            {
                TempData["Error"] =
                    "Dữ liệu chi tiết hóa đơn không nhất quán.";

                return RedirectToAction(nameof(Index));
            }

            ViewBag.BaoGia = baoGia;

            return View(hoaDon);
        }
    }
}
