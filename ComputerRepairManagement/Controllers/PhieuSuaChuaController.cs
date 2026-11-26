
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Controllers
{
    public class PhieuSuaChuasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PhieuSuaChuasController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Hien thi danh sach phieu sua chua
        public async Task<IActionResult> Index()
        {
            ViewBag.KhachHangs = await _context
                .Set<KhachHang>()
                .AsNoTracking()
                .OrderBy(k => k.HoTen)
                .ToListAsync();

            var danhSach = await
                (from p in _context.Set<PhieuSuaChua>()
                 join t in _context.Set<ThietBi>()
                    on p.ThietBiId equals t.Id
                 join k in _context.Set<KhachHang>()
                    on t.KhachHangId equals k.Id
                 orderby p.Id descending
                 select new PhieuSuaChuaViewModel
                 {
                     Id = p.Id,
                     MaPhieu = p.MaPhieu,
                     HoTen = k.HoTen,
                     TenThietBi = t.TenThietBi,
                     MoTaLoi = p.MoTaLoi,
                     TrangThai = p.TrangThai,
                     NgayTiepNhan = p.NgayTiepNhan
                 }).ToListAsync();

            return View(danhSach);
        }

        // Tao phieu sua chua
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoPhieu(
            int khachHangId,
            string? tenThietBi,
            string? moTaLoi)
        {
            tenThietBi = tenThietBi?.Trim();
            moTaLoi = moTaLoi?.Trim();

            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(tenThietBi) ||
                string.IsNullOrWhiteSpace(moTaLoi) ||
                tenThietBi.Length > 100 ||
                moTaLoi.Length > 500)
            {
                TempData["Error"] =
                    "Vui lòng nhập thông tin hợp lệ.";

                return RedirectToAction(nameof(Index));
            }

            var khachHang = await _context
                .Set<KhachHang>()
                .FindAsync(khachHangId);

            if (khachHang == null)
            {
                TempData["Error"] =
                    "Khách hàng không tồn tại.";

                return RedirectToAction(nameof(Index));
            }

            using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            var thietBi = new ThietBi
            {
                KhachHangId = khachHangId,
                TenThietBi = tenThietBi,
                NgayTao = DateTime.Now
            };

            _context.Add(thietBi);
            await _context.SaveChangesAsync();

            var phieu = new PhieuSuaChua
            {
                ThietBiId = thietBi.Id,

                MaPhieu = "SC-" +
                    Guid.NewGuid().ToString("N")
                    .Substring(0, 12)
                    .ToUpperInvariant(),

                MoTaLoi = moTaLoi,
                NgayTiepNhan = DateTime.Now,
                TrangThai = "Mới tiếp nhận"
            };

            _context.Add(phieu);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] =
                "Tạo phiếu sửa chữa thành công.";

            return RedirectToAction(nameof(Index));
        }

        // Cap nhat trang thai
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatTrangThai(
            int id, string trangThai)
        {
            if (!PhieuSuaChuaViewModel.TrangThais
                .Contains(trangThai))
            {
                return BadRequest();
            }

            var phieu = await _context
                .Set<PhieuSuaChua>()
                .FindAsync(id);

            if (phieu == null)
            {
                return NotFound();
            }

            phieu.TrangThai = trangThai;

            if (trangThai == "Đã hoàn thành" ||
                trangThai == "Đã trả máy")
            {
                phieu.NgayHoanThanh ??= DateTime.Now;
            }
            else
            {
                phieu.NgayHoanThanh = null;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Cập nhật trạng thái thành công.";

            return RedirectToAction(nameof(Index));
        }
    }
}
