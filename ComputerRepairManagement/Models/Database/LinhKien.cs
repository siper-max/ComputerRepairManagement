using System;
using System.Collections.Generic;

namespace ComputerRepairManagement.Models.Database;

public partial class LinhKien
{
    public int Id { get; set; }

    public string MaLinhKien { get; set; } = null!;

    public string TenLinhKien { get; set; } = null!;

    public string? HangSanXuat { get; set; }

    public decimal DonGia { get; set; }

    public int SoLuongTon { get; set; }

    public string? MoTa { get; set; }

    public bool HoatDong { get; set; }

    public DateTime NgayTao { get; set; }

    public virtual ICollection<ChiTietBaoGia> ChiTietBaoGia { get; set; } = new List<ChiTietBaoGia>();
}
