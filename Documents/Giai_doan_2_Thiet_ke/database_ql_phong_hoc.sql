IF DB_ID(N'QLPhongHoc_VietMy') IS NULL
BEGIN
    CREATE DATABASE QLPhongHoc_VietMy;
END
GO

USE QLPhongHoc_VietMy;
GO

IF OBJECT_ID(N'dbo.LichPhong', N'U') IS NOT NULL DROP TABLE dbo.LichPhong;
IF OBJECT_ID(N'dbo.LichHoc', N'U') IS NOT NULL DROP TABLE dbo.LichHoc;
IF OBJECT_ID(N'dbo.DangKyPhong', N'U') IS NOT NULL DROP TABLE dbo.DangKyPhong;
IF OBJECT_ID(N'dbo.TrangThietBi', N'U') IS NOT NULL DROP TABLE dbo.TrangThietBi;
IF OBJECT_ID(N'dbo.PhongHoc', N'U') IS NOT NULL DROP TABLE dbo.PhongHoc;
IF OBJECT_ID(N'dbo.NguoiDung', N'U') IS NOT NULL DROP TABLE dbo.NguoiDung;
GO

CREATE TABLE dbo.NguoiDung (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    MaSo        NVARCHAR(30)  NOT NULL UNIQUE,
    HoTen       NVARCHAR(120) NOT NULL,
    Email       NVARCHAR(150) NOT NULL UNIQUE,
    MatKhauHash NVARCHAR(255) NOT NULL,
    VaiTro      NVARCHAR(20)  NOT NULL CHECK (VaiTro IN (N'Admin', N'GiangVien')),
    TrangThai   BIT           NOT NULL DEFAULT 1,
    NgayTao     DATETIME2     NOT NULL DEFAULT GETDATE()
);
GO

CREATE TABLE dbo.PhongHoc (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    MaPhong   NVARCHAR(50)  NOT NULL UNIQUE,
    TenPhong  NVARCHAR(120) NOT NULL,
    CoSo      NVARCHAR(50)  NOT NULL CHECK (CoSo IN (N'Phúc diễn', N'Dinhle', N'Cầu Giấy', N'Online')),
    LoaiPhong NVARCHAR(50)  NOT NULL DEFAULT N'Lý thuyết',
    SucChua   INT           NOT NULL CHECK (SucChua > 0),
    TrangThai NVARCHAR(30)  NOT NULL DEFAULT N'HoatDong'
              CHECK (TrangThai IN (N'HoatDong', N'BaoTri', N'NgungHoatDong')),
    MoTa      NVARCHAR(255) NULL
);
GO

CREATE TABLE dbo.TrangThietBi (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    PhongHocId  INT           NOT NULL,
    TenThietBi  NVARCHAR(150) NOT NULL,
    SoLuong     INT           NOT NULL CHECK (SoLuong >= 0),
    TinhTrang   NVARCHAR(30)  NOT NULL DEFAULT N'Tot'
                CHECK (TinhTrang IN (N'Tot', N'Hong', N'DangSuaChua')),
    GhiChu      NVARCHAR(255) NULL,
    NgayCapNhat DATETIME2     NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_TrangThietBi_PhongHoc FOREIGN KEY (PhongHocId)
        REFERENCES dbo.PhongHoc(Id) ON DELETE CASCADE
);
GO

CREATE TABLE dbo.DangKyPhong (
    Id             INT IDENTITY(1,1) PRIMARY KEY,
    PhongHocId     INT           NOT NULL,
    NguoiDangKyId  INT           NULL,
    TenNguoiDangKy NVARCHAR(120) NULL,
    MaNguoiDangKy  NVARCHAR(30)  NULL,
    LienHe         NVARCHAR(150) NULL,
    NgaySuDung     DATE          NOT NULL,
    Buoi           NVARCHAR(20)  NOT NULL CHECK (Buoi IN (N'Sáng', N'Chiều', N'Tối')),
    GioBatDau      TIME(0)       NOT NULL,
    GioKetThuc     TIME(0)       NOT NULL,
    TenLop         NVARCHAR(150) NOT NULL,
    MonHoc         NVARCHAR(200) NOT NULL,
    LyDo           NVARCHAR(500) NOT NULL,
    GhiChu         NVARCHAR(500) NULL,
    TrangThai      NVARCHAR(30)  NOT NULL DEFAULT N'ChoDuyet'
                   CHECK (TrangThai IN (N'ChoDuyet', N'DaDuyet', N'TuChoi', N'DaHuy')),
    LyDoTuChoi     NVARCHAR(300) NULL,
    NguoiDuyetId   INT           NULL,
    NgayDuyet      DATETIME2     NULL,
    NgayTao        DATETIME2     NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_DangKyPhong_Gio CHECK (GioKetThuc > GioBatDau),
    CONSTRAINT FK_DangKyPhong_PhongHoc FOREIGN KEY (PhongHocId) REFERENCES dbo.PhongHoc(Id),
    CONSTRAINT FK_DangKyPhong_NguoiDangKy FOREIGN KEY (NguoiDangKyId) REFERENCES dbo.NguoiDung(Id),
    CONSTRAINT FK_DangKyPhong_NguoiDuyet FOREIGN KEY (NguoiDuyetId) REFERENCES dbo.NguoiDung(Id)
);
GO

CREATE TABLE dbo.LichPhong (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    PhongHocId    INT           NOT NULL,
    DangKyPhongId INT           NULL,
    TenGiangVien  NVARCHAR(120) NOT NULL,
    NgayHoc       DATE          NOT NULL,
    Buoi          NVARCHAR(20)  NOT NULL CHECK (Buoi IN (N'Sáng', N'Chiều', N'Tối')),
    GioBatDau     TIME(0)       NOT NULL,
    GioKetThuc    TIME(0)       NOT NULL,
    TenLop        NVARCHAR(150) NOT NULL,
    MonHoc        NVARCHAR(200) NOT NULL,
    GhiChu        NVARCHAR(500) NULL,
    NguoiTaoId    INT           NULL,
    NgayTao       DATETIME2     NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_LichPhong_Gio CHECK (GioKetThuc > GioBatDau),
    CONSTRAINT FK_LichPhong_PhongHoc FOREIGN KEY (PhongHocId) REFERENCES dbo.PhongHoc(Id),
    CONSTRAINT FK_LichPhong_DangKyPhong FOREIGN KEY (DangKyPhongId) REFERENCES dbo.DangKyPhong(Id),
    CONSTRAINT FK_LichPhong_NguoiTao FOREIGN KEY (NguoiTaoId) REFERENCES dbo.NguoiDung(Id)
);
GO

CREATE INDEX IX_LichPhong_Phong_Ngay ON dbo.LichPhong (PhongHocId, NgayHoc, GioBatDau, GioKetThuc);
CREATE INDEX IX_DangKyPhong_Phong_Ngay ON dbo.DangKyPhong (PhongHocId, NgaySuDung, TrangThai);
CREATE INDEX IX_DangKyPhong_TraCuu ON dbo.DangKyPhong (MaNguoiDangKy, Id);
GO

INSERT INTO dbo.NguoiDung (MaSo, HoTen, Email, MatKhauHash, VaiTro, TrangThai) VALUES
(N'ADMIN', N'Nguyễn Hữu Bằng',       N'bang12420027@caodangvietmyhanoi.edu.vn', N'HASH_123456', N'Admin',     1),
(N'AD001', N'Nguyễn Thị Phương Anh', N'anhntp@caodangvietmy.edu.vn',            N'HASH_123456', N'Admin',     1),
(N'GV001', N'Lê Trạch Trưởng',       N'truonglt@caodangvietmy.edu.vn',          N'HASH_123456', N'GiangVien', 1),
(N'GV002', N'Nguyễn Thu Hằng',       N'hangnt@caodangvietmy.edu.vn',            N'HASH_123456', N'GiangVien', 1),
(N'GV003', N'Lưu Thị Thảo',          N'thaolt@caodangvietmy.edu.vn',            N'HASH_123456', N'GiangVien', 1),
(N'GV004', N'Lại Minh Vương',        N'vuonglm@caodangvietmy.edu.vn',           N'HASH_123456', N'GiangVien', 1),
(N'GV005', N'Trần Minh Đức',         N'ductm@caodangvietmy.edu.vn',             N'HASH_123456', N'GiangVien', 1),
(N'GV006', N'Trần Thị Tuyết Giang',  N'tran.giang@caodangvietmy.edu.vn',        N'HASH_123456', N'GiangVien', 1),
(N'GV007', N'Phạm Hồng Hạnh',        N'hanh.phamhong12@caodangvietmy.edu.vn',   N'HASH_123456', N'GiangVien', 1),
(N'GV008', N'Nguyễn Thị Ngoan',      N'ngoan.nguyen@caodangvietmy.edu.vn',      N'HASH_123456', N'GiangVien', 1),
(N'GV009', N'Đỗ Việt Khanh Chi',     N'chi.do123@caodangvietmy.edu.vn',         N'HASH_123456', N'GiangVien', 1),
(N'GV010', N'Trần Thị Lan Anh',      N'anh.tran2@caodangvietmy.edu.vn',         N'HASH_123456', N'GiangVien', 1),
(N'GV011', N'Hoàng Thuần Anh',       N'anh.hoang@caodangvietmy.edu.vn',         N'HASH_123456', N'GiangVien', 1),
(N'GV012', N'Đoàn Thanh Tùng',       N'tung.doanthanh@caodangvietmy.edu.vn',    N'HASH_123456', N'GiangVien', 1),
(N'GV013', N'Trần Vân Anh',          N'anh.tranvan@caodangvietmy.edu.vn',       N'HASH_123456', N'GiangVien', 1),
(N'GV014', N'Trần Anh',              N'anh.tran4@caodangvietmy.edu.vn',         N'HASH_123456', N'GiangVien', 1),
(N'GV015', N'Nguyễn Thục Lâm',       N'lam.nguyenthuc@caodangvietmy.edu.vn',    N'HASH_123456', N'GiangVien', 1),
(N'GV016', N'Đỗ Thái Hà',            N'ha.dothai@caodangvietmy.edu.vn',         N'HASH_123456', N'GiangVien', 1),
(N'GV017', N'Bùi Thị Ánh Tuyết',     N'tuyet.buithianh@caodangvietmy.edu.vn',   N'HASH_123456', N'GiangVien', 1),
(N'GV018', N'Trần Thị Thu',          N'thu.tranthi@caodangvietmy.edu.vn',       N'HASH_123456', N'GiangVien', 1),
(N'GV019', N'Lê Anh Thư',            N'thu.leanh@caodangvietmy.edu.vn',         N'HASH_123456', N'GiangVien', 1),
(N'GV020', N'Trần Xuân Lộc',         N'loc.tranxuan@caodangvietmy.edu.vn',      N'HASH_123456', N'GiangVien', 1),
(N'GV021', N'Vũ Thị Thu Hiền',       N'hien.vuthithu@caodangvietmy.edu.vn',     N'HASH_123456', N'GiangVien', 1),
(N'GV022', N'Nguyễn Thị Lan Anh',    N'anh.nguyenthilan@caodangvietmy.edu.vn',  N'HASH_123456', N'GiangVien', 1),
(N'GV023', N'Trần Thị Thu Hương',    N'huong.tranthithu@caodangvietmy.edu.vn',  N'HASH_123456', N'GiangVien', 1),
(N'GV024', N'Cao Thị Kim Ngân',      N'ngan.caothikim@caodangvietmy.edu.vn',    N'HASH_123456', N'GiangVien', 1),
(N'GV025', N'Đàm Văn Luận',          N'luan.damvan@caodangvietmy.edu.vn',       N'HASH_123456', N'GiangVien', 1),
(N'GV026', N'Hà Thị Thu Hà',         N'ha.hathithu@caodangvietmy.edu.vn',       N'HASH_123456', N'GiangVien', 1),
(N'GV027', N'Nguyễn Thị Sen',        N'sennguyen@caodangvietmy.edu.vn',         N'HASH_123456', N'GiangVien', 1),
(N'GV028', N'Phạm Thị Thúy Quỳnh',   N'quynh.pham@caodangvietmy.edu.vn',        N'HASH_123456', N'GiangVien', 1),
(N'GV029', N'Trần Thị Yến',          N'yen.tran@caodangvietmy.edu.vn',          N'HASH_123456', N'GiangVien', 1),
(N'GV030', N'Đinh Hà',               N'ha.dinh2@caodangvietmy.edu.vn',          N'HASH_123456', N'GiangVien', 1),
(N'GV031', N'Lê Thị Quỳnh Mai',      N'mai.le1@caodangvietmy.edu.vn',           N'HASH_123456', N'GiangVien', 1);
GO

INSERT INTO dbo.PhongHoc (MaPhong, TenPhong, CoSo, LoaiPhong, SucChua, TrangThai, MoTa) VALUES
(N'P.101 - PD',    N'Phòng 101 Phúc Diễn',   N'Phúc diễn', N'Lý thuyết',  45,  N'HoatDong', N'Cơ sở Phúc Diễn - Tầng 1'),
(N'P.102 - PD',    N'Phòng 102 Phúc Diễn',   N'Phúc diễn', N'Lý thuyết',  45,  N'HoatDong', N'Cơ sở Phúc Diễn - Tầng 1'),
(N'P.207-DL',      N'Phòng 207 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.209-DL',      N'Phòng 209 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.219-DL',      N'Phòng 219 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.220-DL',      N'Phòng 220 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.P.máy tính 1',N'Phòng Máy tính 1',      N'Dinhle',    N'Thực hành',  35,  N'HoatDong', N'Phòng thực hành CNTT'),
(N'P.509-CG',      N'Phòng 509 Cầu Giấy',    N'Cầu Giấy',  N'Lý thuyết',  45,  N'HoatDong', N'Cơ sở Cầu Giấy - Tầng 5'),
(N'P.511-CG',      N'Phòng 511 Cầu Giấy',    N'Cầu Giấy',  N'Lý thuyết',  45,  N'BaoTri',   N'Đang bảo trì điều hòa'),
(N'P.Hội trường',  N'Hội trường lớn',        N'Dinhle',    N'Hội trường', 120, N'HoatDong', N'Tổ chức hội thảo, bảo vệ đồ án'),
(N'P.Công viên CG',N'Sân thể chất Cầu Giấy', N'Cầu Giấy',  N'Ngoài trời', 60,  N'HoatDong', N'Giáo dục thể chất'),
(N'Online',        N'Phòng học trực tuyến',  N'Online',    N'Online',     100, N'HoatDong', N'Học qua Zoom / Google Meet'),
(N'P.201-DL',      N'Phòng 201 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.202-DL',      N'Phòng 202 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.203-DL',      N'Phòng 203 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.204-DL',      N'Phòng 204 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.205-DL',      N'Phòng 205 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.206-DL',      N'Phòng 206 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.208-DL',      N'Phòng 208 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.210-DL',      N'Phòng 210 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.211-DL',      N'Phòng 211 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.212-DL',      N'Phòng 212 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.213-DL',      N'Phòng 213 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.214-DL',      N'Phòng 214 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.215-DL',      N'Phòng 215 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.216-DL',      N'Phòng 216 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.217-DL',      N'Phòng 217 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.218-DL',      N'Phòng 218 Đinh lê',     N'Dinhle',    N'Lý thuyết',  40,  N'HoatDong', N'Cơ sở Đinh lê - Tầng 2'),
(N'P.P.máy tính 2',N'Phòng Máy tính 2',      N'Dinhle',    N'Thực hành',  35,  N'HoatDong', N'Phòng thực hành CNTT'),
(N'P.Sân DL',      N'Sân thể chất Đinh lê',  N'Dinhle',    N'Ngoài trời', 60,  N'HoatDong', N'Giáo dục thể chất');
GO

INSERT INTO dbo.TrangThietBi (PhongHocId, TenThietBi, SoLuong, TinhTrang, GhiChu) VALUES
(1,  N'Máy chiếu Epson',              1,  N'Tot',         N'Hoạt động ổn định'),
(1,  N'Điều hòa Daikin 18000BTU',     2,  N'Tot',         NULL),
(3,  N'Máy chiếu Sony',               1,  N'Tot',         NULL),
(3,  N'Loa trợ giảng + Micro',        1,  N'DangSuaChua', N'Hỏng pin micro không dây'),
(7,  N'Máy tính để bàn Core i5',      35, N'Tot',         N'Đã cài VS 2022 & SQL Server'),
(7,  N'Máy chiếu Epson',              1,  N'Tot',         NULL),
(9,  N'Điều hòa trung tâm',           2,  N'Hong',        N'Đang chờ thay block lạnh'),
(10, N'Hệ thống âm thanh hội trường', 1,  N'Tot',         N'Gồm 4 micro không dây');
GO

INSERT INTO dbo.DangKyPhong (PhongHocId, NguoiDangKyId, TenNguoiDangKy, MaNguoiDangKy, LienHe, NgaySuDung, Buoi, GioBatDau, GioKetThuc, TenLop, MonHoc, LyDo, GhiChu, TrangThai, LyDoTuChoi, NguoiDuyetId, NgayDuyet) VALUES
(3, 3,    NULL,               NULL,           NULL,                        '2026-12-20', N'Chiều', '13:30', '16:30', N'UDPM23A-01', N'Thực hành triển khai và đào tạo phần mềm', N'Hướng dẫn đồ án nhóm 7',   N'Cần máy chiếu', N'ChoDuyet', NULL, NULL, NULL),
(7, 4,    NULL,               NULL,           NULL,                        '2026-12-19', N'Chiều', '13:30', '17:00', N'UDPM23A-02', N'Thực hành triển khai và đào tạo phần mềm', N'Chấm tiến độ giai đoạn 2', NULL,             N'DaDuyet',  NULL, 1,    GETDATE()),
(9, 5,    NULL,               NULL,           NULL,                        '2026-12-21', N'Sáng',  '08:00', '11:30', N'UDPM24A-01', N'Quản trị dự án với Agile',                 N'Học bù',                   NULL,             N'TuChoi',   N'Phòng P.511-CG đang bảo trì điều hòa', 1, GETDATE()),
(4, NULL, N'Nguyễn Ngọc Đạt', N'61112420252', N'datnn@caodangvietmy.edu.vn','2026-12-26', N'Chiều', '13:30', '16:00', N'UDPM23A-01', N'Ôn tập đồ án môn học',                     N'Họp nhóm chuẩn bị bảo vệ', N'Cần ổ điện',    N'ChoDuyet', NULL, NULL, NULL);
GO

INSERT INTO dbo.LichPhong (PhongHocId, DangKyPhongId, TenGiangVien, NgayHoc, Buoi, GioBatDau, GioKetThuc, TenLop, MonHoc, GhiChu, NguoiTaoId) VALUES
(2,  NULL, N'Lê Trạch Trưởng',    '2026-12-04', N'Sáng',  '07:30', '11:30', N'CNOT K25 -01 + CNOT K23A',  N'Thực tập môi trường sản xuất',              NULL,                       1),
(7,  NULL, N'Nguyễn Thu Hằng',    '2026-12-04', N'Sáng',  '07:30', '11:30', N'UDPM23A-01,UDPM23A-02',     N'Thực hành triển khai và đào tạo phần mềm', NULL,                       1),
(3,  NULL, N'Lưu Thị Thảo',       '2026-12-04', N'Sáng',  '07:30', '11:30', N'UDPM24A-01',                N'Quản trị dự án với Agile',                 N'Lịch tăng cường',         1),
(11, NULL, N'Nguyễn Minh Trâm',   '2026-12-04', N'Sáng',  '08:00', '11:15', N'CSSD24A-02,UDPM24A-02',     N'Giáo dục thể chất',                        NULL,                       1),
(6,  NULL, N'Lại Minh Vương',     '2026-12-04', N'Sáng',  '08:00', '12:00', N'TKDH25-01',                 N'Thiết kế giao diện (web/app)',             NULL,                       1),
(8,  NULL, N'Trần Minh Đức',      '2026-12-04', N'Chiều', '13:00', '17:00', N'UDPM24A-02',                N'Ngoại ngữ 2 - tiếng Nhật 2',               N'Chuyển từ P.511 1 buổi',  1),
(1,  NULL, N'Lê Duy Viên',        '2026-12-04', N'Chiều', '13:00', '17:00', N'CNOT26-01',                 N'Dung sai - Kỹ thuật đo',                   NULL,                       1),
(5,  NULL, N'Hoàng Thị Kim Dung', '2026-12-04', N'Chiều', '13:00', '17:00', N'TKDH24-01',                 N'Thiết kế hồ sơ năng lực (portfolio)',      N'Chuyển lịch từ ST7 sang', 1),
(4,  NULL, N'Trần Thị Thu',       '2026-12-04', N'Chiều', '13:00', '15:15', N'TH25-01',                   N'Tiếng Hàn Nghe 4',                         N'Đã học vào 2/12',         1),
(12, NULL, N'Hoàng Phúc Trình',   '2026-12-04', N'Tối',   '18:30', '21:30', N'CNOT26-01LT',               N'Hệ thống điện - điện tử ô tô',             N'Dạy bù ngày 18/11',       1),
(7,  2,    N'Nguyễn Thu Hằng',    '2026-12-19', N'Chiều', '13:30', '17:00', N'UDPM23A-02',                N'Thực hành triển khai và đào tạo phần mềm', N'Đăng ký: Chấm tiến độ giai đoạn 2', 1);
GO
