
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Controllers
{
    [AllowAnonymous]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class XacNhanBaoGiaController : Controller
    {
        private readonly ApplicationDbContext _context;

        public XacNhanBaoGiaController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Khách hàng xem báo giá
        [HttpGet]
        public async Task<IActionResult> Index(
            int id, string? token)
        {
            Response.Headers["Referrer-Policy"] =
                "no-referrer";

            var baoGia = await _context
                .Set<BaoGia>()
                .AsNoTracking()
                .Include(x => x.ChiTietBaoGia)
                .Include(x => x.PhieuSuaChua)
                    .ThenInclude(x => x.ThietBi)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (baoGia == null ||
                !BaoGiaWorkflow.KiemTraMa(baoGia, token) ||
                baoGia.TrangThai != "Chờ xác nhận" ||
                !baoGia.HanXacNhan.HasValue ||
                baoGia.HanXacNhan.Value <= DateTime.UtcNow ||
                baoGia.PhieuSuaChua.TrangThai != "Chờ xác nhận")
            {
                ViewBag.ThongBao =
                    "Đường dẫn không hợp lệ, đã hết hạn " +
                    "hoặc báo giá đã được xử lý.";

                return View("KetQua");
            }

            ViewBag.Token = token;

            return View(baoGia);
        }

        // Khách hàng đồng ý hoặc từ chối
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhan(
            int id,
            string? token,
            string? quyetDinh,
            string? phanHoi)
        {
            Response.Headers["Referrer-Policy"] =
                "no-referrer";

            if (string.IsNullOrWhiteSpace(token) ||
                token.Length != 64)
            {
                return BadRequest(
                    "Đường dẫn không hợp lệ.");
            }

            if (quyetDinh != "Đồng ý" &&
                quyetDinh != "Từ chối")
            {
                return BadRequest(
                    "Quyết định không hợp lệ.");
            }

            if ((phanHoi?.Trim().Length ?? 0) > 450 ||
                (quyetDinh == "Từ chối" &&
                 string.IsNullOrWhiteSpace(phanHoi)))
            {
                TempData["Error"] =
                    "Vui lòng kiểm tra nội dung phản hồi.";

                return RedirectToAction(
                    nameof(Index),
                    new { id, token });
            }

            try
            {
                string? loi =
                    await BaoGiaWorkflow.XacNhanAsync(
                        _context,
                        id,
                        token,
                        xacNhanQuaAdmin: false,
                        quyetDinh: quyetDinh,
                        phanHoi: phanHoi);

                if (loi != null)
                {
                    TempData["ThongBao"] =
                        "Không thể xác nhận. Đường dẫn " +
                        "không hợp lệ hoặc đã hết hiệu lực.";
                }
                else
                {
                    TempData["DaThanhCong"] = true;

                    TempData["ThongBao"] =
                        quyetDinh == "Đồng ý"
                        ? "Cảm ơn quý khách đã đồng ý báo giá. " +
                          "Chúng tôi sẽ tiến hành sửa chữa."
                        : "Chúng tôi đã ghi nhận việc từ chối " +
                          "báo giá và sẽ liên hệ lại khi cần.";
                }
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is System.Data.Common.DbException)
            {
                TempData["ThongBao"] =
                    "Không thể lưu phản hồi. " +
                    "Vui lòng liên hệ cửa hàng.";
            }

            return RedirectToAction(nameof(KetQua));
        }

        [HttpGet]
        public IActionResult KetQua()
        {
            ViewBag.ThongBao =
                TempData["ThongBao"] ??
                "Vui lòng truy cập đường dẫn báo giá.";

            ViewBag.DaThanhCong =
                TempData["DaThanhCong"] is true;

            return View();
        }
    }
}
