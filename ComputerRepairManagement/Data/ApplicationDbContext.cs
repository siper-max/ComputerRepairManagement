using System;
using System.Collections.Generic;
namespace ComputerRepairManagement.Data;

using Microsoft.EntityFrameworkCore;

using ComputerRepairManagement.Models.Database;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BaoGia> BaoGias { get; set; }

    public virtual DbSet<ChiTietBaoGia> ChiTietBaoGias { get; set; }

    public virtual DbSet<KhachHang> KhachHangs { get; set; }

    public virtual DbSet<LinhKien> LinhKiens { get; set; }

    public virtual DbSet<PhieuSuaChua> PhieuSuaChuas { get; set; }

    public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }

    public virtual DbSet<ThietBi> ThietBis { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BaoGia>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__BaoGias__3214EC07C80F3BC3");

            entity.HasIndex(e => e.MaBaoGia, "UQ__BaoGias__507FF70FD2591003").IsUnique();

            entity.Property(e => e.HinhThucLienHe).HasMaxLength(30);
            entity.Property(e => e.MaBaoGia).HasMaxLength(30);
            entity.Property(e => e.MaXacNhanHash).HasMaxLength(32);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.NoiDung).HasMaxLength(1000);
            entity.Property(e => e.NoiDungLienHe).HasMaxLength(1000);
            entity.Property(e => e.PhanHoiKhachHang).HasMaxLength(500);
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Nháp");

            entity.HasOne(d => d.PhieuSuaChua).WithMany(p => p.BaoGia)
                .HasForeignKey(d => d.PhieuSuaChuaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BaoGias_PhieuSuaChuas");
        });

        modelBuilder.Entity<ChiTietBaoGia>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ChiTietB__3214EC07575DE149");

            entity.Property(e => e.DonGia).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.SoLuong).HasDefaultValue(1);
            entity.Property(e => e.TenHangMuc).HasMaxLength(150);
            entity.Property(e => e.ThanhTien)
                .HasComputedColumnSql("([SoLuong]*[DonGia])", true)
                .HasColumnType("decimal(29, 2)");

            entity.HasOne(d => d.BaoGia).WithMany(p => p.ChiTietBaoGia)
                .HasForeignKey(d => d.BaoGiaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChiTietBaoGias_BaoGias");

            entity.HasOne(d => d.LinhKien).WithMany(p => p.ChiTietBaoGia)
                .HasForeignKey(d => d.LinhKienId)
                .HasConstraintName("FK_ChiTietBaoGias_LinhKiens");
        });

        modelBuilder.Entity<KhachHang>(entity =>
        {
            entity.HasIndex(e => e.HoTen, "IX_KhachHangs_HoTen");

            entity.HasIndex(e => e.SoDienThoai, "IX_KhachHangs_SoDienThoai");

            entity.Property(e => e.DiaChi).HasMaxLength(250);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.HoTen).HasMaxLength(100);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())", "DF_KhachHangs_NgayTao");
            entity.Property(e => e.SoDienThoai).HasMaxLength(20);
        });

        modelBuilder.Entity<LinhKien>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LinhKien__3214EC0783F64998");

            entity.HasIndex(e => e.MaLinhKien, "UQ__LinhKien__05E780BEC1127EA4").IsUnique();

            entity.Property(e => e.DonGia).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.HangSanXuat).HasMaxLength(100);
            entity.Property(e => e.HoatDong).HasDefaultValue(true);
            entity.Property(e => e.MaLinhKien).HasMaxLength(20);
            entity.Property(e => e.MoTa).HasMaxLength(500);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TenLinhKien).HasMaxLength(150);
        });

        modelBuilder.Entity<PhieuSuaChua>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PhieuSua__3214EC0799C3D842");

            entity.HasIndex(e => e.MaPhieu, "UQ__PhieuSua__2660BFE1F89D2D13").IsUnique();

            entity.Property(e => e.ChiPhiDuKien).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.ChiPhiThucTe).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.GhiChuAdmin).HasMaxLength(500);
            entity.Property(e => e.MaPhieu).HasMaxLength(20);
            entity.Property(e => e.MoTaLoi).HasMaxLength(500);
            entity.Property(e => e.NgayTiepNhan).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.PhuongThucThanhToan).HasMaxLength(30);
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Mới tiếp nhận");

            entity.HasOne(d => d.TaiKhoan).WithMany(p => p.PhieuSuaChuas)
                .HasForeignKey(d => d.TaiKhoanId)
                .HasConstraintName("FK_PhieuSuaChuas_TaiKhoans");

            entity.HasOne(d => d.ThietBi).WithMany(p => p.PhieuSuaChuas)
                .HasForeignKey(d => d.ThietBiId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuSuaChuas_ThietBis");
        });

        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__TaiKhoan__3214EC07C89E25FE");

            entity.HasIndex(e => e.TenDangNhap, "UQ__TaiKhoan__55F68FC0CEC87DAA").IsUnique();

            entity.Property(e => e.HoTen).HasMaxLength(100);
            entity.Property(e => e.HoatDong).HasDefaultValue(true);
            entity.Property(e => e.MatKhauHash).HasMaxLength(512);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TenDangNhap).HasMaxLength(50);
        });

        modelBuilder.Entity<ThietBi>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ThietBis__3214EC07DEFED856");

            entity.Property(e => e.HangSanXuat).HasMaxLength(50);
            entity.Property(e => e.MoTa).HasMaxLength(300);
            entity.Property(e => e.Model).HasMaxLength(100);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.SoSerial).HasMaxLength(100);
            entity.Property(e => e.TenThietBi).HasMaxLength(100);

            entity.HasOne(d => d.KhachHang).WithMany(p => p.ThietBis)
                .HasForeignKey(d => d.KhachHangId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThietBis_KhachHangs");
        });
        modelBuilder.Entity<LinhKien>()
        .Property(x => x.SoLuongTon)
        .IsConcurrencyToken();


        modelBuilder.Entity<HoaDon>(entity =>
        {
            entity.ToTable("HoaDons");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.MaHoaDon)
                .IsUnique();

            entity.HasIndex(e => e.PhieuSuaChuaId)
                .IsUnique();

            entity.Property(e => e.MaHoaDon)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(e => e.HoTenKhachHang)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.SoDienThoai)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(e => e.TenThietBi)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.TongTien)
                .HasColumnType("decimal(18,2)");

            entity.Property(e => e.NgayLap)
                .HasDefaultValueSql("SYSDATETIME()");

            entity.HasOne(e => e.PhieuSuaChua)
                .WithOne()
                .HasForeignKey<HoaDon>(e => e.PhieuSuaChuaId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(e => e.TaiKhoan)
                .WithMany()
                .HasForeignKey(e => e.TaiKhoanId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });


        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
