
using System.Data;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ComputerRepairManagement.Models.Database;

namespace ComputerRepairManagement.Data
{
    public static class BaoGiaWorkflow
    {
        // Kiểm tra mã xác nhận
        public static bool KiemTraMa(
            BaoGia baoGia, string? token)
        {
            if (string.IsNullOrWhiteSpace(token) ||
                token.Length != 64 ||
                baoGia.MaXacNhanHash == null)
            {
                return false;
            }

            try
            {
                byte[] maGoc =
                    Convert.FromHexString(token);

                byte[] hash =
                    SHA256.HashData(maGoc);

                return CryptographicOperations
                    .FixedTimeEquals(
                        hash,
                        baoGia.MaXacNhanHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Xử lý phản hồi của khách hàng
        public static async Task<string?> XacNhanAsync(
            ApplicationDbContext context,
            int id,
            string? token,
            bool xacNhanQuaAdmin,
            string? quyetDinh,
            string? phanHoi)
        {
            phanHoi = phanHoi?.Trim() ?? "";

            if (quyetDinh != "Đồng ý" &&
                quyetDinh != "Từ chối")
            {
                return "Quyết định không hợp lệ.";
            }

            if (phanHoi.Length > 450)
            {
                return "Nội dung phản hồi quá dài.";
            }

            if ((quyetDinh == "Từ chối" ||
                 xacNhanQuaAdmin) &&
                string.IsNullOrWhiteSpace(phanHoi))
            {
                return "Vui lòng nhập nội dung phản hồi.";
            }

            await using var transaction =
                await context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var baoGia = await context
                .Set<BaoGia>()
                .Include(x => x.ChiTietBaoGia)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (baoGia == null)
            {
                return "Không tìm thấy báo giá.";
            }

            if (!xacNhanQuaAdmin &&
                !KiemTraMa(baoGia, token))
            {
                return "Đường dẫn xác nhận không hợp lệ.";
            }

            if (baoGia.TrangThai != "Chờ xác nhận")
            {
                return "Báo giá đã được xử lý.";
            }

            if (!baoGia.HanXacNhan.HasValue ||
                baoGia.HanXacNhan.Value <= DateTime.UtcNow)
            {
                return "Báo giá đã hết thời hạn xác nhận.";
            }

            var phieu = await context
                .Set<PhieuSuaChua>()
                .FindAsync(baoGia.PhieuSuaChuaId);

            if (phieu == null ||
                phieu.TrangThai != "Chờ xác nhận")
            {
                return "Trạng thái phiếu không hợp lệ.";
            }

            baoGia.TrangThai = quyetDinh;
            baoGia.NgayPhanHoi = DateTime.Now;

            // Phân biệt nguồn phản hồi
            baoGia.PhanHoiKhachHang = xacNhanQuaAdmin
                ? "Admin ghi nhận: " + phanHoi
                : "Khách hàng trực tuyến: " + phanHoi;

            // Vô hiệu hóa mã sau khi phản hồi
            baoGia.MaXacNhanHash = null;

            if (quyetDinh == "Đồng ý")
            {
                phieu.ChiPhiDuKien =
                    baoGia.ChiTietBaoGia.Sum(x =>
                        x.SoLuong * x.DonGia);

                phieu.TrangThai = "Đang sửa chữa";
            }
            else
            {
                phieu.ChiPhiDuKien = null;
                phieu.TrangThai = "Đang kiểm tra";
            }

            await context.SaveChangesAsync();

            await transaction.CommitAsync();

            return null;
        }
    }
}
