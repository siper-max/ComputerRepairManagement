using System;
using System.Collections.Generic;

namespace ComputerRepairManagement.Models.Database;

public partial class BaoGia
{
    public int Id { get; set; }

    public int PhieuSuaChuaId { get; set; }

    public string MaBaoGia { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    public string TrangThai { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public DateTime? NgayGui { get; set; }

    public DateTime? NgayPhanHoi { get; set; }

    public string? HinhThucLienHe { get; set; }

    public string? NoiDungLienHe { get; set; }

    public string? PhanHoiKhachHang { get; set; }

    public byte[]? MaXacNhanHash { get; set; }

    public DateTime? HanXacNhan { get; set; }

    public virtual ICollection<ChiTietBaoGia> ChiTietBaoGia { get; set; } = new List<ChiTietBaoGia>();

    public virtual PhieuSuaChua PhieuSuaChua { get; set; } = null!;
}
