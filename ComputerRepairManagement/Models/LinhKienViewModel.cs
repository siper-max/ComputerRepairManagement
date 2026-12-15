
using System.ComponentModel.DataAnnotations;

namespace ComputerRepairManagement.Models
{
    public class LinhKienViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã linh kiện.")]
        [StringLength(20)]
        public string MaLinhKien { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập tên linh kiện.")]
        [StringLength(150)]
        public string TenLinhKien { get; set; } = "";

        [StringLength(100)]
        public string? HangSanXuat { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99",
            ErrorMessage = "Đơn giá không hợp lệ.")]
        public decimal DonGia { get; set; }

        [Range(0, int.MaxValue,
            ErrorMessage = "Số lượng tồn không được âm.")]
        public int SoLuongTon { get; set; }

        [StringLength(500)]
        public string? MoTa { get; set; }

        public int? SoLuongTonBanDau { get; set; }
    }
}
