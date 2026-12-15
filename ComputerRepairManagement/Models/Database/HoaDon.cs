
using System;

namespace ComputerRepairManagement.Models.Database;

public partial class HoaDon
{
    public int Id { get; set; }

    public string MaHoaDon { get; set; } = null!;

    public int PhieuSuaChuaId { get; set; }

    public string HoTenKhachHang { get; set; } = null!;

    public string SoDienThoai { get; set; } = null!;

    public string TenThietBi { get; set; } = null!;

    public decimal TongTien { get; set; }

    public DateTime NgayLap { get; set; }

    public int TaiKhoanId { get; set; }

    public virtual PhieuSuaChua PhieuSuaChua
    { get; set; } = null!;

    public virtual TaiKhoan TaiKhoan
    { get; set; } = null!;
}
