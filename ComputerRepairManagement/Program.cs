
using ComputerRepairManagement.Data;
using ComputerRepairManagement.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký MVC
builder.Services.AddControllersWithViews();

// Kết nối SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Đăng ký dịch vụ băm mật khẩu
builder.Services.AddScoped<
    IPasswordHasher<TaiKhoan>,
    PasswordHasher<TaiKhoan>>();

// Cấu hình đăng nhập bằng Cookie
builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/TaiKhoans/DangNhap";

        options.AccessDeniedPath = "/TaiKhoans/DangNhap";

        options.Cookie.Name = "ComputerRepair.Admin";

        options.Cookie.HttpOnly = true;

        options.Cookie.SecurePolicy =
            CookieSecurePolicy.Always;

        options.Cookie.SameSite =
            SameSiteMode.Lax;

        options.ExpireTimeSpan =
            TimeSpan.FromHours(8);

        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();


// Tạo tài khoản Admin ban đầu trên môi trường Development
if (app.Environment.IsDevelopment())
{
    var tenDangNhap =
        app.Configuration["AdminSeed:TenDangNhap"];

    var matKhau =
        app.Configuration["AdminSeed:MatKhau"];

    if (!string.IsNullOrWhiteSpace(tenDangNhap) &&
        !string.IsNullOrWhiteSpace(matKhau))
    {
        if (matKhau.Length < 12 ||
            matKhau.Length > 128 ||
            tenDangNhap.Length > 50)
        {
            throw new InvalidOperationException(
                "Thông tin tài khoản AdminSeed không hợp lệ.");
        }

        using var scope = app.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var passwordHasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<TaiKhoan>>();

        bool daTonTai = await context
            .Set<TaiKhoan>()
            .AnyAsync(t =>
                t.TenDangNhap == tenDangNhap);

        if (!daTonTai)
        {
            var admin = new TaiKhoan
            {
                TenDangNhap = tenDangNhap,
                HoTen = "Quản trị viên",
                HoatDong = true,
                NgayTao = DateTime.Now
            };

            admin.MatKhauHash =
                passwordHasher.HashPassword(
                    admin, matKhau);

            context.Add(admin);

            await context.SaveChangesAsync();
        }
    }
}


// Cấu hình HTTP Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

// Xác thực đăng nhập
app.UseAuthentication();

// Kiểm tra quyền truy cập
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=TraCuu}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
