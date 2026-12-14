using System;
using System.Collections.Generic;

namespace ComputerRepairManagement.Models.Database;

public partial class PhieuSuaChua
{
    public int Id { get; set; }

    public int ThietBiId { get; set; }

    public string MaPhieu { get; set; } = null!;

    public string MoTaLoi { get; set; } = null!;

    public DateTime NgayTiepNhan { get; set; }

    public DateTime? NgayHenTra { get; set; }

    public DateTime? NgayHoanThanh { get; set; }

    public string TrangThai { get; set; } = null!;

    public decimal? ChiPhiDuKien { get; set; }

    public decimal? ChiPhiThucTe { get; set; }

    public string? GhiChuAdmin { get; set; }

    public int? TaiKhoanId { get; set; }

    public bool DaThanhToan { get; set; }

    public DateTime? NgayThanhToan { get; set; }

    public string? PhuongThucThanhToan { get; set; }

    public DateTime? NgayTraMay { get; set; }

    public virtual ICollection<BaoGia> BaoGia { get; set; } = new List<BaoGia>();

    public virtual TaiKhoan? TaiKhoan { get; set; }

    public virtual ThietBi ThietBi { get; set; } = null!;
}
