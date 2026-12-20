using System;
using System.Collections.Generic;

namespace ComputerRepairManagement.Models.Database;

public partial class ThietBi
{
    public int Id { get; set; }

    public int KhachHangId { get; set; }

    public string TenThietBi { get; set; } = null!;

    public string? HangSanXuat { get; set; }

    public string? Model { get; set; }

    public string? SoSerial { get; set; }

    public string? MoTa { get; set; }

    public DateTime NgayTao { get; set; }

    public virtual KhachHang KhachHang { get; set; } = null!;

    public virtual ICollection<PhieuSuaChua> PhieuSuaChuas { get; set; } = new List<PhieuSuaChua>();
}
