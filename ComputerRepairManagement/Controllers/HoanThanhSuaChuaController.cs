
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HoanThanhSuaChuaController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HoanThanhSuaChuaController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Hiển thị giao diện hoàn thành sửa chữa
        [HttpGet]
        public async Task<IActionResult> Index(
            int phieuSuaChuaId)
        {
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

            if (phieu.TrangThai != "Đang sửa chữa")
            {
                TempData["Error"] =
                    "Phiếu chưa đủ điều kiện hoàn thành.";

                return RedirectToAction(
                    "Index", "PhieuSuaChuas");
            }

            var baoGias = await _context
                .Set<BaoGia>()
                .AsNoTracking()
                .Include(x => x.ChiTietBaoGia)
                    .ThenInclude(x => x.LinhKien)
                .Where(x =>
                    x.PhieuSuaChuaId == phieu.Id &&
                    x.TrangThai == "Đồng ý")
                .Take(2)
                .ToListAsync();

            if (baoGias.Count != 1)
            {
                TempData["Error"] =
                    "Phiếu phải có đúng một báo giá đã được đồng ý.";

                return RedirectToAction(
                    "Index", "PhieuSuaChuas");
            }

            var baoGia = baoGias[0];

            var khachHang = await _context
                .Set<KhachHang>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == phieu.ThietBi.KhachHangId);

            ViewBag.MaPhieu = phieu.MaPhieu;
            ViewBag.HoTen = khachHang?.HoTen;
            ViewBag.SoDienThoai = khachHang?.SoDienThoai;
            ViewBag.TenThietBi = phieu.ThietBi.TenThietBi;
            ViewBag.BaoGia = baoGia;
            ViewBag.GhiChuAdmin = phieu.GhiChuAdmin;

            return View(baoGia);
        }

        // Lưu kết quả và tự động trừ tồn kho
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HoanThanh(
            HoanThanhSuaChuaViewModel model)
        {
            IActionResult BaoLoi(string message)
            {
                TempData["Error"] = message;

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        phieuSuaChuaId =
                            model.PhieuSuaChuaId
                    });
            }

            if (!ModelState.IsValid ||
                model.ChiTiets == null ||
                model.ChiTiets.Count == 0 ||
                model.ChiTiets.Count > 101)
            {
                return BaoLoi(
                    "Thông tin hoàn thành không hợp lệ.");
            }

            // Không cho gửi trùng ID chi tiết
            if (model.ChiTiets
                .GroupBy(x => x.ChiTietBaoGiaId)
                .Any(g => g.Count() > 1))
            {
                return BaoLoi(
                    "Danh sách hạng mục bị trùng.");
            }

            try
            {
                await using var transaction =
                    await _context.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                var phieu = await _context
                    .Set<PhieuSuaChua>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.Id == model.PhieuSuaChuaId);

                if (phieu == null)
                {
                    return NotFound();
                }

                // Ngăn hoàn thành hai lần
                if (phieu.TrangThai != "Đang sửa chữa" ||
                    phieu.DaThanhToan)
                {
                    TempData["Error"] =
                        "Phiếu đã được xử lý hoặc " +
                        "chưa đủ điều kiện hoàn thành.";

                    return RedirectToAction(
                        "Index", "PhieuSuaChuas");
                }

                var baoGias = await _context
                    .Set<BaoGia>()
                    .Include(x => x.ChiTietBaoGia)
                    .Where(x =>
                        x.PhieuSuaChuaId == phieu.Id &&
                        x.TrangThai == "Đồng ý")
                    .Take(2)
                    .ToListAsync();

                if (baoGias.Count != 1 ||
                    baoGias[0].Id != model.BaoGiaId)
                {
                    return BaoLoi(
                        "Báo giá không hợp lệ.");
                }

                var baoGia = baoGias[0];

                var chiTiets = baoGia.ChiTietBaoGia
                    .ToList();

                if (chiTiets.Count !=
                    model.ChiTiets.Count)
                {
                    return BaoLoi(
                        "Danh sách hạng mục không đầy đủ.");
                }

                var duLieuNhap = model.ChiTiets
                    .ToDictionary(
                        x => x.ChiTietBaoGiaId,
                        x => x.SoLuongThucTe);

                decimal tongTien = 0;

                var linhKienSuDung =
                    new Dictionary<int, long>();

                // Kiểm tra toàn bộ hạng mục
                foreach (var item in chiTiets)
                {
                    if (!duLieuNhap.TryGetValue(
                        item.Id, out int soLuong))
                    {
                        return BaoLoi(
                            "Hạng mục không hợp lệ.");
                    }

                    if (soLuong < 0 ||
                        soLuong > item.SoLuong)
                    {
                        return BaoLoi(
                            $"Số lượng thực tế của " +
                            $"{item.TenHangMuc} không hợp lệ.");
                    }

                    item.SoLuongThucTe = soLuong;

                    tongTien +=
                        soLuong * item.DonGia;

                    if (item.LinhKienId.HasValue &&
                        soLuong > 0)
                    {
                        int linhKienId =
                            item.LinhKienId.Value;

                        if (!linhKienSuDung.ContainsKey(
                            linhKienId))
                        {
                            linhKienSuDung[linhKienId] = 0;
                        }

                        linhKienSuDung[linhKienId] +=
                            soLuong;
                    }
                }

                if (tongTien < 0 ||
                    tongTien > 9999999999999999.99m)
                {
                    return BaoLoi(
                        "Chi phí thực tế không hợp lệ.");
                }

                var ghiChu = model.GhiChuAdmin?.Trim();

                // Chỉ cho phép hoàn thành một lần
                int soPhieuCapNhat = await _context
                    .Set<PhieuSuaChua>()
                    .Where(x =>
                        x.Id == phieu.Id &&
                        x.TrangThai == "Đang sửa chữa" &&
                        !x.DaThanhToan)
                    .ExecuteUpdateAsync(setters => setters

                        .SetProperty(
                            x => x.TrangThai,
                            "Đã hoàn thành")

                        .SetProperty(
                            x => x.ChiPhiThucTe,
                            (decimal?)tongTien)

                        .SetProperty(
                            x => x.NgayHoanThanh,
                            (DateTime?)DateTime.Now)

                        .SetProperty(
                            x => x.GhiChuAdmin,
                            ghiChu));

                if (soPhieuCapNhat != 1)
                {
                    return BaoLoi(
                        "Phiếu đã được xử lý.");
                }

                // Trừ kho trực tiếp tại SQL Server
                foreach (var item in
                    linhKienSuDung.OrderBy(x => x.Key))
                {
                    int linhKienId = item.Key;

                    if (item.Value > int.MaxValue)
                    {
                        return BaoLoi(
                            "Số lượng sử dụng vượt giới hạn.");
                    }

                    int soLuong = (int)item.Value;

                    int affected = await _context
                        .Set<LinhKien>()
                        .Where(x =>
                            x.Id == linhKienId &&
                            x.SoLuongTon >= soLuong)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                x => x.SoLuongTon,
                                x => x.SoLuongTon - soLuong));

                    if (affected != 1)
                    {
                        return BaoLoi(
                            "Không đủ tồn kho linh kiện. " +
                            "Chưa lưu kết quả sửa chữa.");
                    }
                }

                // Lưu số lượng sử dụng thực tế
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] =
                    "Hoàn thành sửa chữa thành công. " +
                    "Đã cập nhật chi phí thực tế và tồn kho.";

                return RedirectToAction(
                    "Index", "PhieuSuaChuas");
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is System.Data.Common.DbException)
            {
                return BaoLoi(
                    "Không thể hoàn thành sửa chữa. " +
                    "Vui lòng kiểm tra và thử lại.");
            }
        }
    }
}
