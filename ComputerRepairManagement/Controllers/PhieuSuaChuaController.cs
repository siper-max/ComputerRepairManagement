
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models;
using ComputerRepairManagement.Models.Database;
using Microsoft.AspNetCore.Authorization;
namespace ComputerRepairManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class PhieuSuaChuasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PhieuSuaChuasController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách phiếu sửa chữa
        public async Task<IActionResult> Index()
        {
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

        // API lấy danh sách thiết bị của khách hàng
        [HttpGet]
        public async Task<IActionResult> LayThietBi(
            int khachHangId)
        {
            if (khachHangId <= 0)
            {
                return BadRequest();
            }

            var danhSach = await _context
                .Set<ThietBi>()
                .AsNoTracking()
                .Where(t => t.KhachHangId == khachHangId)
                .OrderByDescending(t => t.Id)
                .Select(t => new
                {
                    id = t.Id,
                    tenThietBi = t.TenThietBi
                })
                .ToListAsync();

            return Json(danhSach);
        }

        // Tạo phiếu sửa chữa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoPhieu(
            int khachHangId,
            int? thietBiId,
            string? tenThietBi,
            string? moTaLoi)
        {
            tenThietBi = tenThietBi?.Trim();
            moTaLoi = moTaLoi?.Trim();

            // Kiểm tra thông tin chung
            if (!ModelState.IsValid ||
                khachHangId <= 0 ||
                string.IsNullOrWhiteSpace(moTaLoi) ||
                moTaLoi.Length > 500)
            {
                TempData["Error"] =
                    "Vui lòng chọn khách hàng và nhập mô tả lỗi hợp lệ.";

                return RedirectToAction(nameof(Index));
            }

            bool dungThietBiCu = thietBiId.HasValue &&
                                 thietBiId.Value > 0;

            // Kiểm tra tên nếu thêm thiết bị mới
            if (!dungThietBiCu &&
                (string.IsNullOrWhiteSpace(tenThietBi) ||
                 tenThietBi.Length > 100))
            {
                TempData["Error"] =
                    "Vui lòng nhập tên thiết bị hợp lệ.";

                return RedirectToAction(nameof(Index));
            }

            // Kiểm tra khách hàng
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

            int idThietBi;

            // Trường hợp sử dụng thiết bị cũ
            if (dungThietBiCu)
            {
                var thietBiCu = await _context
                    .Set<ThietBi>()
                    .FirstOrDefaultAsync(t =>
                        t.Id == thietBiId.Value &&
                        t.KhachHangId == khachHangId);

                if (thietBiCu == null)
                {
                    TempData["Error"] =
                        "Thiết bị không thuộc khách hàng đã chọn.";

                    return RedirectToAction(nameof(Index));
                }

                idThietBi = thietBiCu.Id;
            }
            // Trường hợp thêm thiết bị mới
            else
            {
                var thietBiMoi = new ThietBi
                {
                    KhachHangId = khachHangId,
                    TenThietBi = tenThietBi!,
                    NgayTao = DateTime.Now
                };

                _context.Add(thietBiMoi);
                await _context.SaveChangesAsync();

                idThietBi = thietBiMoi.Id;
            }

            // Tạo phiếu sửa chữa
            var phieu = new PhieuSuaChua
            {
                ThietBiId = idThietBi,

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


        // Cập nhật trạng thái tiếp nhận và kiểm tra
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatTrangThai(
            int id, string trangThai)
        {
            if (trangThai != "Mới tiếp nhận" &&
                trangThai != "Đang kiểm tra")
            {
                TempData["Error"] =
                    "Trạng thái này phải được cập nhật " +
                    "thông qua quy trình sửa chữa.";

                return RedirectToAction(nameof(Index));
            }

            int affected = await _context
                .Set<PhieuSuaChua>()
                .Where(p =>
                    p.Id == id &&
                    (p.TrangThai == "Mới tiếp nhận" ||
                     p.TrangThai == "Đang kiểm tra"))
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        p => p.TrangThai,
                        trangThai));

            if (affected == 0)
            {
                TempData["Error"] =
                    "Không thể thay đổi trạng thái của phiếu này.";
            }
            else
            {
                TempData["Success"] =
                    "Cập nhật trạng thái thành công.";
            }

            return RedirectToAction(nameof(Index));
        }

    }
}
