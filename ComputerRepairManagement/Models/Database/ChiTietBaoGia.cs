using System;
using System.Collections.Generic;

namespace ComputerRepairManagement.Models.Database;

public partial class ChiTietBaoGia
{
    public int Id { get; set; }

    public int BaoGiaId { get; set; }

    public int? LinhKienId { get; set; }

    public string TenHangMuc { get; set; } = null!;

    public int SoLuong { get; set; }

    public decimal DonGia { get; set; }

    public decimal? ThanhTien { get; set; }

    public int SoLuongThucTe { get; set; }

    public virtual BaoGia BaoGia { get; set; } = null!;

    public virtual LinhKien? LinhKien { get; set; }
}
