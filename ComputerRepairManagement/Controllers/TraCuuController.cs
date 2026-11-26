
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Controllers
{
    public class TraCuuController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TraCuuController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Hien thi trang tra cuu
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // Tim kiem phieu sua chua
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            string? maPhieu,
            string? soDienThoai)
        {
            ViewBag.DaTraCuu = true;

            if (string.IsNullOrWhiteSpace(maPhieu) ||
                string.IsNullOrWhiteSpace(soDienThoai))
            {
                return View();
            }

            maPhieu = maPhieu.Trim().ToUpperInvariant();
            soDienThoai = soDienThoai.Trim();

            if (maPhieu.Length > 20 ||
                soDienThoai.Length > 20)
            {
                return View();
            }

            var ketQua = await
                (from p in _context.Set<PhieuSuaChua>()

                 join t in _context.Set<ThietBi>()
                    on p.ThietBiId equals t.Id

                 join k in _context.Set<KhachHang>()
                    on t.KhachHangId equals k.Id

                 where p.MaPhieu == maPhieu
                    && k.SoDienThoai == soDienThoai

                 select new PhieuSuaChuaViewModel
                 {
                     MaPhieu = p.MaPhieu,
                     TenThietBi = t.TenThietBi,
                     TrangThai = p.TrangThai,
                     NgayTiepNhan = p.NgayTiepNhan
                 }).FirstOrDefaultAsync();

            return View(ketQua);
        }
    }
}
