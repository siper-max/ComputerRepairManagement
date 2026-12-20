
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class LinhKiensController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LinhKiensController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Danh sách, tìm kiếm và phân trang
        public async Task<IActionResult> Index(
            string? searchString, int page = 1)
        {
            const int pageSize = 10;

            var query = _context.Set<LinhKien>()
                .AsNoTracking()
                .AsQueryable();

            // Thống kê toàn bộ kho
            ViewBag.TongLinhKien =
                await query.CountAsync();

            ViewBag.TongTonKho =
                await query.SumAsync(x => (long)x.SoLuongTon);

            ViewBag.SapHetHang =
                await query.CountAsync(x =>
                    x.HoatDong &&
                    x.SoLuongTon <= 5);

            searchString = searchString?.Trim();

            // Tìm kiếm linh kiện
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(x =>
                    x.MaLinhKien.Contains(searchString) ||
                    x.TenLinhKien.Contains(searchString) ||
                    (x.HangSanXuat != null &&
                     x.HangSanXuat.Contains(searchString)));
            }

            int totalRecords = await query.CountAsync();

            int totalPages = Math.Max(1,
                (int)Math.Ceiling(
                    totalRecords / (double)pageSize));

            page = Math.Clamp(page, 1, totalPages);

            var danhSach = await query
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

        // Thêm hoặc sửa linh kiện
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(
            LinhKienViewModel model)
        {
            model.MaLinhKien =
                model.MaLinhKien?.Trim()
                    .ToUpperInvariant() ?? "";

            model.TenLinhKien =
                model.TenLinhKien?.Trim() ?? "";

            model.HangSanXuat =
                model.HangSanXuat?.Trim();

            model.MoTa = model.MoTa?.Trim();

            // Kiểm tra thông tin
            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(model.MaLinhKien) ||
                string.IsNullOrWhiteSpace(model.TenLinhKien) ||
                model.Id < 0 ||
                model.DonGia < 0 ||
                model.SoLuongTon < 0)
            {
                TempData["Error"] =
                    "Thông tin linh kiện không hợp lệ.";

                return RedirectToAction(nameof(Index));
            }

            // Kiểm tra trùng mã linh kiện
            bool biTrung = await _context
                .Set<LinhKien>()
                .AnyAsync(x =>
                    x.MaLinhKien == model.MaLinhKien &&
                    x.Id != model.Id);

            if (biTrung)
            {
                TempData["Error"] =
                    "Mã linh kiện đã tồn tại.";

                return RedirectToAction(nameof(Index));
            }

            LinhKien linhKien;

            if (model.Id == 0)
            {
                // Thêm linh kiện mới
                linhKien = new LinhKien
                {
                    HoatDong = true,
                    NgayTao = DateTime.Now
                };

                _context.Add(linhKien);
            }
            else
            {
                // Sửa linh kiện hiện có
                var existing = await _context
                    .Set<LinhKien>()
                    .FindAsync(model.Id);

                if (existing == null)
                {
                    return NotFound();
                }

                if (!model.SoLuongTonBanDau.HasValue ||
                    existing.SoLuongTon != model.SoLuongTonBanDau.Value)
                {
                    TempData["Error"] =
                        "Tồn kho đã thay đổi. " +
                        "Vui lòng tải lại và chỉnh sửa.";

                    return RedirectToAction(nameof(Index));
                }

                // Kiểm tra tồn kho khi thực hiện lệnh UPDATE
                _context.Entry(existing)
                    .Property(x => x.SoLuongTon)
                    .OriginalValue = model.SoLuongTonBanDau.Value;


                linhKien = existing;
            }

            linhKien.MaLinhKien = model.MaLinhKien;
            linhKien.TenLinhKien = model.TenLinhKien;
            linhKien.HangSanXuat = model.HangSanXuat;
            linhKien.DonGia = model.DonGia;
            linhKien.SoLuongTon = model.SoLuongTon;
            linhKien.MoTa = model.MoTa;


            try
            {
                await _context.SaveChangesAsync();

                TempData["Success"] = model.Id == 0
                    ? "Thêm linh kiện thành công."
                    : "Cập nhật linh kiện thành công.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] =
                    "Dữ liệu tồn kho vừa thay đổi. " +
                    "Vui lòng tải lại trang và thử lại.";
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                      (sqlEx.Number == 2601 ||
                       sqlEx.Number == 2627))
            {
                TempData["Error"] =
                    "Mã linh kiện đã tồn tại.";
            }


            return RedirectToAction(nameof(Index));
        }

        // Ngừng sử dụng hoặc kích hoạt lại
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiTrangThai(int id)
        {
            var linhKien = await _context
                .Set<LinhKien>()
                .FindAsync(id);

            if (linhKien == null)
            {
                return NotFound();
            }

            linhKien.HoatDong = !linhKien.HoatDong;

            await _context.SaveChangesAsync();

            TempData["Success"] = linhKien.HoatDong
                ? "Đã kích hoạt lại linh kiện."
                : "Đã ngừng sử dụng linh kiện.";

            return RedirectToAction(nameof(Index));
        }
    }
}
