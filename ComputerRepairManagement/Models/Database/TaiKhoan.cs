using System;
using System.Collections.Generic;

namespace ComputerRepairManagement.Models.Database;

public partial class TaiKhoan
{
    public int Id { get; set; }

    public string TenDangNhap { get; set; } = null!;

    public string MatKhauHash { get; set; } = null!;

    public string HoTen { get; set; } = null!;

    public bool HoatDong { get; set; }

    public DateTime NgayTao { get; set; }

    public virtual ICollection<PhieuSuaChua> PhieuSuaChuas { get; set; } = new List<PhieuSuaChua>();
}
