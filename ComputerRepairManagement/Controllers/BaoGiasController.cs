using System.Security.Cryptography;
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
    public class BaoGiasController : Controller
    {
        private readonly ApplicationDbContext _context;

        private const decimal MaxTien =
            9999999999999999.99m;

        public BaoGiasController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Danh sách báo giá
        public async Task<IActionResult> Index(
            string? searchString, int page = 1)
        {
            const int pageSize = 10;

            var query = _context.Set<BaoGia>()
                .AsNoTracking()
                .AsQueryable();

            searchString = searchString?.Trim();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(x =>
                    x.MaBaoGia.Contains(searchString) ||
                    x.PhieuSuaChua.MaPhieu.Contains(searchString));
            }

            int totalRecords = await query.CountAsync();

            int totalPages = Math.Max(1,
                (int)Math.Ceiling(
                    totalRecords / (double)pageSize));

            page = Math.Clamp(page, 1, totalPages);

            var danhSach = await query
                .Include(x => x.PhieuSuaChua)
                .Include(x => x.ChiTietBaoGia)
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

        // Hiển thị giao diện tạo báo giá
        [HttpGet]
        public async Task<IActionResult> TaoBaoGia(
            int phieuSuaChuaId)
        {
            var phieu = await _context
                .Set<PhieuSuaChua>()
                .AsNoTracking()
                .Include(p => p.ThietBi)
                .FirstOrDefaultAsync(p =>
                    p.Id == phieuSuaChuaId);

            if (phieu == null)
            {
                return NotFound();
            }

            if (phieu.TrangThai != "Mới tiếp nhận" &&
                phieu.TrangThai != "Đang kiểm tra")
            {
                TempData["Error"] =
                    "Phiếu hiện không thể lập báo giá.";

                return RedirectToAction(
                    "Index", "PhieuSuaChuas");
            }

            bool daCoBaoGia = await _context
                .Set<BaoGia>()
                .AnyAsync(x =>
                    x.PhieuSuaChuaId == phieuSuaChuaId &&
                    (x.TrangThai == "Nháp" ||
                     x.TrangThai == "Chờ xác nhận" ||
                     x.TrangThai == "Đồng ý"));

            if (daCoBaoGia)
            {
                TempData["Error"] =
                    "Phiếu đã có báo giá cần xử lý.";

                return RedirectToAction(nameof(Index));
            }

            var khachHang = await _context
                .Set<KhachHang>()
                .AsNoTracking()
                .FirstOrDefaultAsync(k =>
                    k.Id == phieu.ThietBi.KhachHangId);

            ViewBag.MaPhieu = phieu.MaPhieu;
            ViewBag.TenThietBi = phieu.ThietBi.TenThietBi;
            ViewBag.HoTen = khachHang?.HoTen;
            ViewBag.SoDienThoai = khachHang?.SoDienThoai;
            ViewBag.MoTaLoi = phieu.MoTaLoi;

            ViewBag.LinhKiens = await _context
                .Set<LinhKien>()
                .AsNoTracking()
                .Where(x =>
                    x.HoatDong &&
                    x.SoLuongTon > 0)
                .OrderBy(x => x.TenLinhKien)
                .ToListAsync();

            return View(new BaoGiaViewModel
            {
                PhieuSuaChuaId = phieu.Id
            });
        }

        // Lưu báo giá
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoBaoGia(
            BaoGiaViewModel model)
        {
            model.NoiDung = model.NoiDung?.Trim() ?? "";

            IActionResult BaoLoi(string message)
            {
                TempData["Error"] = message;

                return RedirectToAction(
                    nameof(TaoBaoGia),
                    new
                    {
                        phieuSuaChuaId =
                            model.PhieuSuaChuaId
                    });
            }

            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(model.NoiDung) ||
                model.NoiDung.Length > 1000 ||
                model.TienCong < 0 ||
                model.TienCong > MaxTien ||
                decimal.Round(model.TienCong, 2) !=
                    model.TienCong)
            {
                return BaoLoi(
                    "Thông tin báo giá không hợp lệ.");
            }

            var chiTiets = model.ChiTiets ?? new();

            if (chiTiets.Count > 100 ||
                chiTiets.Any(x =>
                    x.LinhKienId <= 0 ||
                    x.SoLuong <= 0))
            {
                return BaoLoi(
                    "Danh sách linh kiện không hợp lệ.");
            }

            // Gộp linh kiện trùng nhau
            var danhSachChon = chiTiets
                .GroupBy(x => x.LinhKienId)
                .Select(g => new
                {
                    LinhKienId = g.Key,
                    SoLuong = g.Sum(x => (long)x.SoLuong)
                })
                .ToList();

            if (danhSachChon.Count == 0 &&
                model.TienCong == 0)
            {
                return BaoLoi(
                    "Báo giá phải có linh kiện hoặc tiền công.");
            }

            // Transaction để lưu đồng bộ dữ liệu
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            try
            {
                var phieu = await _context
                    .Set<PhieuSuaChua>()
                    .FindAsync(model.PhieuSuaChuaId);

                if (phieu == null)
                {
                    return NotFound();
                }

                if (phieu.TrangThai != "Mới tiếp nhận" &&
                    phieu.TrangThai != "Đang kiểm tra")
                {
                    TempData["Error"] =
                        "Phiếu hiện không thể lập báo giá.";

                    return RedirectToAction(
                        "Index", "PhieuSuaChuas");
                }

                bool daCoBaoGia = await _context
                    .Set<BaoGia>()
                    .AnyAsync(x =>
                        x.PhieuSuaChuaId == phieu.Id &&
                        (x.TrangThai == "Nháp" ||
                         x.TrangThai == "Chờ xác nhận" ||
                         x.TrangThai == "Đồng ý"));

                if (daCoBaoGia)
                {
                    TempData["Error"] =
                        "Phiếu đã có báo giá cần xử lý.";

                    return RedirectToAction(nameof(Index));
                }

                var ids = danhSachChon
                    .Select(x => x.LinhKienId)
                    .ToList();

                var linhKiens = await _context
                    .Set<LinhKien>()
                    .Where(x => ids.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id);

                var danhSachChiTiet =
                    new List<ChiTietBaoGia>();

                decimal tongTien = model.TienCong;

                // Kiểm tra từng linh kiện
                foreach (var item in danhSachChon)
                {
                    if (!linhKiens.TryGetValue(
                            item.LinhKienId,
                            out var linhKien) ||
                        !linhKien.HoatDong)
                    {
                        return BaoLoi(
                            "Linh kiện không tồn tại " +
                            "hoặc đã ngừng sử dụng.");
                    }

                    if (item.SoLuong > linhKien.SoLuongTon)
                    {
                        return BaoLoi(
                            $"Linh kiện {linhKien.TenLinhKien} " +
                            "không đủ số lượng tồn kho.");
                    }

                    decimal thanhTien =
                        linhKien.DonGia * item.SoLuong;

                    if (thanhTien > MaxTien - tongTien)
                    {
                        return BaoLoi(
                            "Tổng tiền báo giá vượt giới hạn.");
                    }

                    tongTien += thanhTien;

                    danhSachChiTiet.Add(
                        new ChiTietBaoGia
                        {
                            LinhKienId = linhKien.Id,
                            TenHangMuc =
                                linhKien.TenLinhKien,

                            SoLuong = (int)item.SoLuong,
                            DonGia = linhKien.DonGia,
                            SoLuongThucTe = 0
                        });
                }

                // Thêm hạng mục tiền công
                if (model.TienCong > 0)
                {
                    danhSachChiTiet.Add(
                        new ChiTietBaoGia
                        {
                            LinhKienId = null,
                            TenHangMuc = "Tiền công sửa chữa",
                            SoLuong = 1,
                            DonGia = model.TienCong,
                            SoLuongThucTe = 0
                        });
                }

                // Tạo báo giá
                var baoGia = new BaoGia
                {
                    PhieuSuaChuaId = phieu.Id,

                    MaBaoGia = "BG-" +
                        Guid.NewGuid().ToString("N")
                        .Substring(0, 12)
                        .ToUpperInvariant(),

                    NoiDung = model.NoiDung,
                    TrangThai = "Nháp",
                    NgayTao = DateTime.Now
                };

                foreach (var chiTiet in danhSachChiTiet)
                {
                    baoGia.ChiTietBaoGia.Add(chiTiet);
                }

                _context.Add(baoGia);

                // Phiếu đang được kiểm tra
                phieu.TrangThai = "Đang kiểm tra";

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] =
                    "Lập báo giá thành công.";

                return RedirectToAction(
                    nameof(ChiTiet),
                    new { id = baoGia.Id });
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                TempData["Error"] =
                    "Không thể lưu báo giá. Vui lòng thử lại.";

                return RedirectToAction(
                    nameof(TaoBaoGia),
                    new
                    {
                        phieuSuaChuaId =
                            model.PhieuSuaChuaId
                    });
            }
        }

        // Xem chi tiết báo giá
        [HttpGet]
        public async Task<IActionResult> ChiTiet(int id)
        {
            var baoGia = await _context
                .Set<BaoGia>()
                .AsNoTracking()
                .Include(x => x.ChiTietBaoGia)
                .Include(x => x.PhieuSuaChua)
                    .ThenInclude(p => p.ThietBi)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (baoGia == null)
            {
                return NotFound();
            }

            var khachHang = await _context
                .Set<KhachHang>()
                .AsNoTracking()
                .FirstOrDefaultAsync(k =>
                    k.Id == baoGia.PhieuSuaChua
                        .ThietBi.KhachHangId);

            ViewBag.HoTen = khachHang?.HoTen;
            ViewBag.SoDienThoai = khachHang?.SoDienThoai;

            return View(baoGia);
        }

        // Hủy báo giá nháp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyBaoGia(int id)
        {
            int affected = await _context
                .Set<BaoGia>()
                .Where(x =>
                    x.Id == id &&
                    x.TrangThai == "Nháp")
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        x => x.TrangThai,
                        "Đã hủy"));

            if (affected == 0)
            {
                TempData["Error"] =
                    "Chỉ được hủy báo giá ở trạng thái Nháp.";
            }
            else
            {
                TempData["Success"] =
                    "Đã hủy báo giá.";
            }

            return RedirectToAction(
                nameof(ChiTiet),
                new { id });
        }

        // Phát hành báo giá và tạo đường dẫn xác nhận
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiBaoGia(
            int id,
            string? hinhThucLienHe,
            string? noiDungLienHe)
        {
            IActionResult BaoLoi(string message)
            {
                TempData["Error"] = message;

                return RedirectToAction(
                    nameof(ChiTiet), new { id });
            }

            string[] hinhThucs =
            {
        "Điện thoại",
        "Email",
        "Zalo",
        "Trực tiếp"
    };

            noiDungLienHe = noiDungLienHe?.Trim();

            if (!hinhThucs.Contains(hinhThucLienHe) ||
                string.IsNullOrWhiteSpace(noiDungLienHe) ||
                noiDungLienHe.Length > 1000)
            {
                return BaoLoi(
                    "Thông tin liên hệ không hợp lệ.");
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var baoGia = await _context
                    .Set<BaoGia>()
                    .Include(x => x.ChiTietBaoGia)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (baoGia == null)
                {
                    return NotFound();
                }

                if (baoGia.TrangThai != "Nháp")
                {
                    return BaoLoi(
                        "Chỉ được phát hành báo giá nháp.");
                }

                if (!baoGia.ChiTietBaoGia.Any())
                {
                    return BaoLoi(
                        "Báo giá chưa có hạng mục chi phí.");
                }

                var phieu = await _context
                    .Set<PhieuSuaChua>()
                    .FindAsync(baoGia.PhieuSuaChuaId);

                if (phieu == null ||
                    phieu.TrangThai != "Đang kiểm tra")
                {
                    return BaoLoi(
                        "Phiếu chưa ở trạng thái đang kiểm tra.");
                }

                // Tạo mã xác nhận ngẫu nhiên 256 bit
                byte[] maGoc =
                    RandomNumberGenerator.GetBytes(32);

                string token =
                    Convert.ToHexString(maGoc);

                string? link = Url.Action(
                    "Index",
                    "XacNhanBaoGia",
                    new
                    {
                        id = baoGia.Id,
                        token = token
                    });

                if (string.IsNullOrEmpty(link))
                {
                    return BaoLoi(
                        "Không thể tạo đường dẫn xác nhận.");
                }

                // Chỉ lưu hash, không lưu mã gốc
                baoGia.MaXacNhanHash =
                    SHA256.HashData(maGoc);

                baoGia.HanXacNhan =
                    DateTime.UtcNow.AddHours(48);

                baoGia.NgayGui = DateTime.Now;
                baoGia.HinhThucLienHe = hinhThucLienHe;
                baoGia.NoiDungLienHe = noiDungLienHe;
                baoGia.TrangThai = "Chờ xác nhận";

                phieu.TrangThai = "Chờ xác nhận";

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["LinkXacNhan"] = link;

                TempData["Success"] =
                    "Đã phát hành báo giá. " +
                    "Hãy sao chép đường dẫn gửi khách hàng.";

                return RedirectToAction(
                    nameof(ChiTiet), new { id });
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is System.Data.Common.DbException)
            {
                return BaoLoi(
                    "Không thể phát hành báo giá. Vui lòng thử lại.");
            }
        }


        // Admin ghi nhận phản hồi từ khách hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GhiNhanPhanHoi(
            int id,
            string? quyetDinh,
            string? phanHoi,
            bool daXacMinh)
        {
            if (!daXacMinh)
            {
                TempData["Error"] =
                    "Bạn phải xác nhận đã trao đổi với khách hàng.";

                return RedirectToAction(
                    nameof(ChiTiet), new { id });
            }

            try
            {
                string? loi = await BaoGiaWorkflow.XacNhanAsync(
                    _context,
                    id,
                    token: null,
                    xacNhanQuaAdmin: true,
                    quyetDinh: quyetDinh,
                    phanHoi: phanHoi);

                if (loi != null)
                {
                    TempData["Error"] = loi;
                }
                else
                {
                    TempData["Success"] =
                        "Đã ghi nhận phản hồi của khách hàng.";
                }
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is System.Data.Common.DbException)
            {
                TempData["Error"] =
                    "Không thể lưu phản hồi. Vui lòng thử lại.";
            }

            return RedirectToAction(
                nameof(ChiTiet), new { id });
        }



        // Kết thúc báo giá đã hết hạn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KetThucBaoGiaHetHan(
            int id)
        {
            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var baoGia = await _context
                    .Set<BaoGia>()
                    .FindAsync(id);

                if (baoGia == null)
                {
                    return NotFound();
                }

                if (baoGia.TrangThai != "Chờ xác nhận" ||
                    !baoGia.HanXacNhan.HasValue ||
                    baoGia.HanXacNhan.Value > DateTime.UtcNow)
                {
                    TempData["Error"] =
                        "Báo giá chưa hết hạn.";

                    return RedirectToAction(
                        nameof(ChiTiet), new { id });
                }

                var phieu = await _context
                    .Set<PhieuSuaChua>()
                    .FindAsync(baoGia.PhieuSuaChuaId);

                if (phieu == null ||
                    phieu.TrangThai != "Chờ xác nhận")
                {
                    TempData["Error"] =
                        "Trạng thái phiếu không hợp lệ.";

                    return RedirectToAction(
                        nameof(ChiTiet), new { id });
                }

                baoGia.TrangThai = "Hết hạn";
                baoGia.MaXacNhanHash = null;

                phieu.TrangThai = "Đang kiểm tra";
                phieu.ChiPhiDuKien = null;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] =
                    "Đã kết thúc báo giá hết hạn. " +
                    "Có thể lập báo giá mới.";
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is System.Data.Common.DbException)
            {
                TempData["Error"] =
                    "Không thể cập nhật báo giá.";
            }

            return RedirectToAction(
                nameof(ChiTiet), new { id });
        }

    }
}
