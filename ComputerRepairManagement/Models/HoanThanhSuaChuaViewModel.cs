
using System.ComponentModel.DataAnnotations;

namespace ComputerRepairManagement.Models
{
    public class HoanThanhSuaChuaViewModel
    {
        [Range(1, int.MaxValue)]
        public int PhieuSuaChuaId { get; set; }

        [Range(1, int.MaxValue)]
        public int BaoGiaId { get; set; }

        [StringLength(500)]
        public string? GhiChuAdmin { get; set; }

        public List<HangMucThucTeViewModel> ChiTiets
        { get; set; } = new();
    }

    public class HangMucThucTeViewModel
    {
        [Range(1, int.MaxValue)]
        public int ChiTietBaoGiaId { get; set; }

        [Range(0, int.MaxValue)]
        public int SoLuongThucTe { get; set; }
    }
}
