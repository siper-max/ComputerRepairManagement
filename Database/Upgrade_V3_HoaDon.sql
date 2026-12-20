
USE ComputerRepairManagementDb;
GO

IF OBJECT_ID(N'dbo.HoaDons', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HoaDons
    (
        Id INT IDENTITY(1,1) NOT NULL,

        MaHoaDon NVARCHAR(30) NOT NULL,

        PhieuSuaChuaId INT NOT NULL,

        HoTenKhachHang NVARCHAR(100) NOT NULL,

        SoDienThoai NVARCHAR(20) NOT NULL,

        TenThietBi NVARCHAR(100) NOT NULL,

        TongTien DECIMAL(18,2) NOT NULL,

        NgayLap DATETIME2 NOT NULL
            CONSTRAINT DF_HoaDons_NgayLap
            DEFAULT SYSDATETIME(),

        TaiKhoanId INT NOT NULL,

        CONSTRAINT PK_HoaDons
            PRIMARY KEY (Id),

        CONSTRAINT UQ_HoaDons_MaHoaDon
            UNIQUE (MaHoaDon),

        CONSTRAINT UQ_HoaDons_PhieuSuaChuaId
            UNIQUE (PhieuSuaChuaId),

        CONSTRAINT FK_HoaDons_PhieuSuaChuas
            FOREIGN KEY (PhieuSuaChuaId)
            REFERENCES dbo.PhieuSuaChuas(Id),

        CONSTRAINT FK_HoaDons_TaiKhoans
            FOREIGN KEY (TaiKhoanId)
            REFERENCES dbo.TaiKhoans(Id),

        CONSTRAINT CK_HoaDons_TongTien
            CHECK (TongTien >= 0)
    );
END;
GO

SELECT * FROM dbo.HoaDons;
