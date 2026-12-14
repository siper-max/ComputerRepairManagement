
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models;
using ComputerRepairManagement.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ComputerRepairManagement.Controllers
{
    public class TaiKhoansController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly IPasswordHasher<TaiKhoan> _passwordHasher;

        public TaiKhoansController(
            ApplicationDbContext context,
            IPasswordHasher<TaiKhoan> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // Hiển thị trang đăng nhập
        [HttpGet]
        [AllowAnonymous]
        public IActionResult DangNhap(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(
                    "Index", "PhieuSuaChuas");
            }

            return View(new DangNhapViewModel
            {
                ReturnUrl = returnUrl
            });
        }

        // Xử lý đăng nhập
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangNhap(
            DangNhapViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string tenDangNhap =
                model.TenDangNhap.Trim();

            var taiKhoan = await _context
                .Set<TaiKhoan>()
                .FirstOrDefaultAsync(t =>
                    t.TenDangNhap == tenDangNhap &&
                    t.HoatDong);

            if (taiKhoan == null)
            {
                model.MatKhau = "";
                ModelState.Remove(nameof(model.MatKhau));

                ModelState.AddModelError("",
                    "Tên đăng nhập hoặc mật khẩu không chính xác.");

                return View(model);
            }

            var ketQua = _passwordHasher
                .VerifyHashedPassword(
                    taiKhoan,
                    taiKhoan.MatKhauHash,
                    model.MatKhau);

            if (ketQua == PasswordVerificationResult.Failed)
            {
                model.MatKhau = "";
                ModelState.Remove(nameof(model.MatKhau));

                ModelState.AddModelError("",
                    "Tên đăng nhập hoặc mật khẩu không chính xác.");

                return View(model);
            }

            // Cập nhật hash nếu cần
            if (ketQua ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                taiKhoan.MatKhauHash =
                    _passwordHasher.HashPassword(
                        taiKhoan, model.MatKhau);

                await _context.SaveChangesAsync();
            }

            // Thông tin người dùng đăng nhập
            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    taiKhoan.Id.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    taiKhoan.HoTen),

                new Claim(
                    ClaimTypes.Role,
                    "Admin")
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var principal =
                new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = false
                });

            // Quay về trang yêu cầu trước khi đăng nhập
            if (!string.IsNullOrEmpty(model.ReturnUrl) &&
                Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToAction(
                "Index", "PhieuSuaChuas");
        }

        // Đăng xuất
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction(nameof(DangNhap));
        }
    }
}
