using System;
using System.Collections.Generic;
using ComputerRepairManagement.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace ComputerRepairManagement.Data;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<KhachHang> KhachHangs { get; set; }

    public virtual DbSet<PhieuSuaChua> PhieuSuaChuas { get; set; }

    public virtual DbSet<ThietBi> ThietBis { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<KhachHang>(entity =>
        {
            entity.Property(e => e.DiaChi).HasMaxLength(250);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.HoTen).HasMaxLength(100);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())", "DF_KhachHangs_NgayTao");
            entity.Property(e => e.SoDienThoai).HasMaxLength(20);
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
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Mới tiếp nhận");

            entity.HasOne(d => d.ThietBi).WithMany(p => p.PhieuSuaChuas)
                .HasForeignKey(d => d.ThietBiId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuSuaChuas_ThietBis");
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

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
