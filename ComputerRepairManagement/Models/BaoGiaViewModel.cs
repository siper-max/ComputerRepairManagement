
using System.ComponentModel.DataAnnotations;

namespace ComputerRepairManagement.Models
{
    public class BaoGiaViewModel
    {
        [Range(1, int.MaxValue)]
        public int PhieuSuaChuaId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung báo giá.")]
        [StringLength(1000)]
        public string NoiDung { get; set; } = "";

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal TienCong { get; set; }

        public List<HangMucBaoGiaViewModel> ChiTiets
        { get; set; } = new();
    }

    public class HangMucBaoGiaViewModel
    {
        [Range(1, int.MaxValue)]
        public int LinhKienId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Số lượng phải lớn hơn 0.")]
        public int SoLuong { get; set; }
    }
}
