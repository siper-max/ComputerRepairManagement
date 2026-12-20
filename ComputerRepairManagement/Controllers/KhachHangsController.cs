
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models.Database;
using Microsoft.AspNetCore.Authorization;
namespace ComputerRepairManagement.Controllers

{
    [Authorize(Roles = "Admin")]
    public class KhachHangsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public KhachHangsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách khách hàng

        public async Task<IActionResult> Index(
            string? searchString, int page = 1)
        {
            const int pageSize = 10;

            var query = _context.Set<KhachHang>()
                .AsNoTracking()
                .AsQueryable();

            searchString = searchString?.Trim();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(x =>
                    x.HoTen.Contains(searchString) ||
                    x.SoDienThoai.StartsWith(searchString));
            }

            int totalRecords = await query.CountAsync();

            int totalPages = Math.Max(1,
                (int)Math.Ceiling(totalRecords / (double)pageSize));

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


        // Tìm kiếm khách hàng khi tạo phiếu sửa chữa
        [HttpGet]
        public async Task<IActionResult> TimKiem(string? keyword)
        {
            keyword = keyword?.Trim();

            if (string.IsNullOrWhiteSpace(keyword) ||
                keyword.Length < 2)
            {
                return Json(Array.Empty<object>());
            }

            var danhSach = await _context.Set<KhachHang>()
                .AsNoTracking()
                .Where(x =>
                    x.HoTen.Contains(keyword) ||
                    x.SoDienThoai.StartsWith(keyword))
                .OrderBy(x => x.HoTen)
                .ThenBy(x => x.Id)
                .Take(10)
                .Select(x => new
                {
                    id = x.Id,
                    hoTen = x.HoTen,
                    soDienThoai = x.SoDienThoai
                })
                .ToListAsync();

            return Json(danhSach);
        }




        // Thêm hoặc sửa khách hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(
            int id, string? hoTen, string? soDienThoai)
        {
            hoTen = hoTen?.Trim();
            soDienThoai = soDienThoai?.Trim();

            // Kiểm tra thông tin hợp lệ
            if (string.IsNullOrWhiteSpace(hoTen) ||
                string.IsNullOrWhiteSpace(soDienThoai) ||
                hoTen.Length > 100 ||
                soDienThoai.Length > 20)
            {
                TempData["Error"] = "Thông tin không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            // Kiểm tra trùng số điện thoại
            bool biTrung = await _context.Set<KhachHang>()
                .AnyAsync(x =>
                    x.SoDienThoai == soDienThoai &&
                    x.Id != id);

            if (biTrung)
            {
                TempData["Error"] =
                    "Số điện thoại này đã tồn tại trong hệ thống. " +
                    "Vui lòng kiểm tra lại thông tin khách hàng.";

                return RedirectToAction(nameof(Index));
            }

            // Thêm khách hàng mới
            if (id == 0)
            {
                var khachHang = new KhachHang
                {
                    HoTen = hoTen,
                    SoDienThoai = soDienThoai,
                    NgayTao = DateTime.Now
                };

                _context.Add(khachHang);
            }
            // Chỉnh sửa khách hàng
            else
            {
                var khachHang = await _context
                    .Set<KhachHang>().FindAsync(id);

                if (khachHang == null)
                    return NotFound();

                khachHang.HoTen = hoTen;
                khachHang.SoDienThoai = soDienThoai;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        // Xóa khách hàng

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var khachHang = await _context
                .Set<KhachHang>()
                .FindAsync(id);

            if (khachHang == null)
            {
                return NotFound();
            }

            var coThietBi = await _context
                .Set<ThietBi>()
                .AnyAsync(x => x.KhachHangId == id);

            if (coThietBi)
            {
                TempData["Error"] =
                    "Không thể xóa khách hàng đã có thiết bị.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Remove(khachHang);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Không thể xóa vì dữ liệu đang được sử dụng.";
            }

            return RedirectToAction(nameof(Index));
        }

    }
}
