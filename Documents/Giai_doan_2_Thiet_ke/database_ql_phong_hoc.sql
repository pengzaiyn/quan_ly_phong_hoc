-- ============================================================================
-- ĐỀ TÀI 7: XÂY DỰNG ỨNG DỤNG WEB QUẢN LÝ PHÒNG HỌC TRƯỜNG CAO ĐẲNG VIỆT MỸ
-- Hệ quản trị CSDL: Microsoft SQL Server
-- Người thiết kế: Nguyễn Thị Phương Anh
-- Ghi chú: Cấu trúc và Seed Data tham chiếu theo https://lichhoc.vietmycollege.com/
-- ============================================================================

IF DB_ID(N'QLPhongHoc_VietMy') IS NULL
BEGIN
    CREATE DATABASE QLPhongHoc_VietMy;
END
GO

USE QLPhongHoc_VietMy;
GO

-- Xóa bảng cũ nếu chạy lại script (theo thứ tự phụ thuộc khóa ngoại)
IF OBJECT_ID(N'dbo.DangKyPhong', N'U') IS NOT NULL DROP TABLE dbo.DangKyPhong;
IF OBJECT_ID(N'dbo.LichHoc', N'U') IS NOT NULL DROP TABLE dbo.LichHoc;
IF OBJECT_ID(N'dbo.TrangThietBi', N'U') IS NOT NULL DROP TABLE dbo.TrangThietBi;
IF OBJECT_ID(N'dbo.PhongHoc', N'U') IS NOT NULL DROP TABLE dbo.PhongHoc;
IF OBJECT_ID(N'dbo.NguoiDung', N'U') IS NOT NULL DROP TABLE dbo.NguoiDung;
GO

-- ============================================================================
-- 1. BẢNG NGƯỜI DÙNG (Admin / Giảng viên / Sinh viên)
-- ============================================================================
CREATE TABLE dbo.NguoiDung (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    MaSo        NVARCHAR(30)  NOT NULL UNIQUE,
    HoTen       NVARCHAR(120) NOT NULL,
    Email       NVARCHAR(150) NOT NULL UNIQUE,
    MatKhauHash NVARCHAR(255) NOT NULL,
    VaiTro      NVARCHAR(20)  NOT NULL CHECK (VaiTro IN (N'Admin', N'GiangVien', N'SinhVien')),
    TrangThai   BIT           NOT NULL DEFAULT 1, -- 1: Hoạt động, 0: Đã khóa
    NgayTao     DATETIME2     NOT NULL DEFAULT GETDATE()
);
GO

-- ============================================================================
-- 2. BẢNG PHÒNG HỌC (Gắn với Cơ sở thực tế của CĐ Việt Mỹ)
-- ============================================================================
CREATE TABLE dbo.PhongHoc (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    MaPhong   NVARCHAR(50)  NOT NULL UNIQUE,
    TenPhong  NVARCHAR(120) NOT NULL,
    CoSo      NVARCHAR(50)  NOT NULL CHECK (CoSo IN (N'Phúc diễn', N'Dinhle', N'Cầu Giấy', N'Online')),
    LoaiPhong NVARCHAR(50)  NOT NULL DEFAULT N'Lý thuyết', -- Lý thuyết, Thực hành, Hội trường, Ngoài trời, Online
    SucChua   INT           NOT NULL CHECK (SucChua > 0),
    TrangThai NVARCHAR(30)  NOT NULL DEFAULT N'HoatDong'
              CHECK (TrangThai IN (N'HoatDong', N'BaoTri', N'NgungHoatDong')),
    MoTa      NVARCHAR(255) NULL
);
GO

-- ============================================================================
-- 3. BẢNG TRANG THIẾT BỊ TRONG TỪNG PHÒNG
-- ============================================================================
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

-- ============================================================================
-- 4. BẢNG LỊCH HỌC TẠI CÁC PHÒNG (Khớp cấu trúc lichhoc.vietmycollege.com)
-- ============================================================================
CREATE TABLE dbo.LichHoc (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    PhongHocId   INT           NOT NULL,
    GiangVienId  INT           NULL,          -- Liên kết tài khoản GV (nếu có)
    TenGiangVien NVARCHAR(120) NOT NULL,      -- Tên hiển thị giảng viên
    NgayHoc      DATE          NOT NULL,
    Buoi         NVARCHAR(20)  NOT NULL CHECK (Buoi IN (N'Sáng', N'Chiều', N'Tối')),
    GioBatDau    TIME(0)       NOT NULL,
    GioKetThuc   TIME(0)       NOT NULL,
    TenLop       NVARCHAR(150) NOT NULL,      -- Hỗ trợ lớp đơn hoặc ghép (vd: UDPM23A-01,UDPM23A-02)
    MonHoc       NVARCHAR(200) NOT NULL,
    GhiChu       NVARCHAR(500) NULL,          -- Vd: Lịch tăng cường, Chuyển từ P.511 1 buổi, link Zoom...
    NguoiTaoId   INT           NULL,
    NgayTao      DATETIME2     NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_LichHoc_Gio CHECK (GioKetThuc > GioBatDau),
    CONSTRAINT FK_LichHoc_PhongHoc FOREIGN KEY (PhongHocId) REFERENCES dbo.PhongHoc(Id),
    CONSTRAINT FK_LichHoc_GiangVien FOREIGN KEY (GiangVienId) REFERENCES dbo.NguoiDung(Id),
    CONSTRAINT FK_LichHoc_NguoiTao FOREIGN KEY (NguoiTaoId) REFERENCES dbo.NguoiDung(Id)
);
GO

-- ============================================================================
-- 5. BẢNG ĐĂNG KÝ SỬ DỤNG PHÒNG HỌC (Giảng viên gửi, Admin duyệt)
-- ============================================================================
CREATE TABLE dbo.DangKyPhong (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    PhongHocId   INT           NOT NULL,
    GiangVienId  INT           NOT NULL,
    NgaySuDung   DATE          NOT NULL,
    Buoi         NVARCHAR(20)  NOT NULL CHECK (Buoi IN (N'Sáng', N'Chiều', N'Tối')),
    GioBatDau    TIME(0)       NOT NULL,
    GioKetThuc   TIME(0)       NOT NULL,
    TenLop       NVARCHAR(150) NOT NULL,
    MonHoc       NVARCHAR(200) NOT NULL,
    LyDo         NVARCHAR(500) NOT NULL,
    GhiChu       NVARCHAR(500) NULL,
    TrangThai    NVARCHAR(30)  NOT NULL DEFAULT N'ChoDuyet'
                 CHECK (TrangThai IN (N'ChoDuyet', N'DaDuyet', N'TuChoi', N'DaHuy')),
    LyDoTuChoi   NVARCHAR(300) NULL,
    NguoiDuyetId INT           NULL,
    NgayDuyet    DATETIME2     NULL,
    NgayTao      DATETIME2     NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_DangKyPhong_Gio CHECK (GioKetThuc > GioBatDau),
    CONSTRAINT FK_DangKyPhong_PhongHoc FOREIGN KEY (PhongHocId) REFERENCES dbo.PhongHoc(Id),
    CONSTRAINT FK_DangKyPhong_GiangVien FOREIGN KEY (GiangVienId) REFERENCES dbo.NguoiDung(Id),
    CONSTRAINT FK_DangKyPhong_NguoiDuyet FOREIGN KEY (NguoiDuyetId) REFERENCES dbo.NguoiDung(Id)
);
GO

-- Index hỗ trợ tìm kiếm & kiểm tra trùng lịch nhanh theo Phòng + Ngày
CREATE INDEX IX_LichHoc_Phong_Ngay ON dbo.LichHoc (PhongHocId, NgayHoc, GioBatDau, GioKetThuc);
CREATE INDEX IX_DangKyPhong_Phong_Ngay ON dbo.DangKyPhong (PhongHocId, NgaySuDung, TrangThai);
GO

-- ============================================================================
-- 6. SEED DATA MẪU (Dữ liệu thực tế tham khảo từ lichhoc.vietmycollege.com)
-- ============================================================================

-- 6.1. Người dùng (Mật khẩu mẫu đều là 123456 - sẽ hash bằng Identity/BCrypt khi code)
INSERT INTO dbo.NguoiDung (MaSo, HoTen, Email, MatKhauHash, VaiTro, TrangThai) VALUES
(N'AD001', N'Nguyễn Thị Phương Anh', N'anhntp@caodangvietmy.edu.vn', N'HASH_123456', N'Admin', 1),
(N'GV001', N'Nguyễn Hữu Bằng',       N'bangnh@caodangvietmy.edu.vn', N'HASH_123456', N'GiangVien', 1),
(N'GV002', N'Nguyễn Thu Hằng',       N'hangnt@caodangvietmy.edu.vn', N'HASH_123456', N'GiangVien', 1),
(N'GV003', N'Lưu Thị Thảo',          N'thaolt@caodangvietmy.edu.vn', N'HASH_123456', N'GiangVien', 1),
(N'GV004', N'Lại Minh Vương',        N'vuonglm@caodangvietmy.edu.vn', N'HASH_123456', N'GiangVien', 1),
(N'GV005', N'Trần Minh Đức',         N'ductm@caodangvietmy.edu.vn', N'HASH_123456', N'GiangVien', 1),
(N'SV001', N'Nguyễn Ngọc Đạt',       N'datnn@caodangvietmy.edu.vn', N'HASH_123456', N'SinhVien', 1);
GO

-- 6.2. Phòng học theo 4 Cơ sở của CĐ Việt Mỹ
INSERT INTO dbo.PhongHoc (MaPhong, TenPhong, CoSo, LoaiPhong, SucChua, TrangThai, MoTa) VALUES
(N'P.101 - PD',    N'Phòng 101 Phúc Diễn',     N'Phúc diễn', N'Lý thuyết',  45, N'HoatDong', N'Cơ sở Phúc Diễn - Tầng 1'),
(N'P.102 - PD',    N'Phòng 102 Phúc Diễn',     N'Phúc diễn', N'Lý thuyết',  45, N'HoatDong', N'Cơ sở Phúc Diễn - Tầng 1'),
(N'P.207-DL',      N'Phòng 207 Đinh Lễ',       N'Dinhle',    N'Lý thuyết',  40, N'HoatDong', N'Cơ sở Đinh Lễ - Tầng 2'),
(N'P.209-DL',      N'Phòng 209 Đinh Lễ',       N'Dinhle',    N'Lý thuyết',  40, N'HoatDong', N'Cơ sở Đinh Lễ - Tầng 2'),
(N'P.219-DL',      N'Phòng 219 Đinh Lễ',       N'Dinhle',    N'Lý thuyết',  40, N'HoatDong', N'Cơ sở Đinh Lễ - Tầng 2'),
(N'P.220-DL',      N'Phòng 220 Đinh Lễ',       N'Dinhle',    N'Lý thuyết',  40, N'HoatDong', N'Cơ sở Đinh Lễ - Tầng 2'),
(N'P.P.máy tính 1',N'Phòng Máy tính 1',        N'Dinhle',    N'Thực hành',  35, N'HoatDong', N'Phòng thực hành CNTT'),
(N'P.509-CG',      N'Phòng 509 Cầu Giấy',      N'Cầu Giấy',  N'Lý thuyết',  45, N'HoatDong', N'Cơ sở Cầu Giấy - Tầng 5'),
(N'P.511-CG',      N'Phòng 511 Cầu Giấy',      N'Cầu Giấy',  N'Lý thuyết',  45, N'BaoTri',   N'Đang bảo trì điều hòa'),
(N'P.Hội trường',  N'Hội trường lớn',          N'Dinhle',    N'Hội trường', 120, N'HoatDong', N'Tổ chức hội thảo, bảo vệ đồ án'),
(N'P.Công viên CG',N'Sân thể chất Cầu Giấy',   N'Cầu Giấy',  N'Ngoài trời', 60, N'HoatDong', N'Giáo dục thể chất'),
(N'Online',        N'Phòng học trực tuyến',    N'Online',    N'Online',     100, N'HoatDong', N'Học qua Zoom / Google Meet');
GO

-- 6.3. Trang thiết bị trong từng phòng
INSERT INTO dbo.TrangThietBi (PhongHocId, TenThietBi, SoLuong, TinhTrang, GhiChu) VALUES
(1, N'Máy chiếu Epson',             1,  N'Tot',         N'Hoạt động ổn định'),
(1, N'Điều hòa Daikin 18000BTU',    2,  N'Tot',         NULL),
(3, N'Máy chiếu Sony',              1,  N'Tot',         NULL),
(3, N'Loa trợ giảng + Micro',       1,  N'DangSuaChua', N'Hỏng pin micro không dây'),
(7, N'Máy tính để bàn Core i5',     35, N'Tot',         N'Đã cài VS 2022 & SQL Server'),
(7, N'Máy chiếu Epson',             1,  N'Tot',         NULL),
(9, N'Điều hòa trung tâm',          2,  N'Hong',        N'Đang chờ thay block lạnh'),
(10,N'Hệ thống âm thanh hội trường',1,  N'Tot',         N'Gồm 4 micro không dây');
GO

-- 6.4. Lịch học mẫu (trích xuất từ ngày 04/12/2026 trên lichhoc.vietmycollege.com)
INSERT INTO dbo.LichHoc (PhongHocId, GiangVienId, TenGiangVien, NgayHoc, Buoi, GioBatDau, GioKetThuc, TenLop, MonHoc, GhiChu, NguoiTaoId) VALUES
(2,  NULL, N'Lê Trạch Trưởng',   '2026-12-04', N'Sáng',  '07:30', '11:30', N'CNOT K25 -01 + CNOT K23A',  N'Thực tập môi trường sản xuất',               NULL,                        1),
(7,  3,    N'Nguyễn Thu Hằng',   '2026-12-04', N'Sáng',  '07:30', '11:30', N'UDPM23A-01,UDPM23A-02',     N'Thực hành triển khai và đào tạo phần mềm',  NULL,                        1),
(3,  4,    N'Lưu Thị Thảo',      '2026-12-04', N'Sáng',  '07:30', '11:30', N'UDPM24A-01',                N'Quản trị dự án với Agile',                  N'Lịch tăng cường',          1),
(11, NULL, N'Nguyễn Minh Trâm',  '2026-12-04', N'Sáng',  '08:00', '11:15', N'CSSD24A-02,UDPM24A-02',     N'Giáo dục thể chất',                         NULL,                        1),
(6,  5,    N'Lại Minh Vương',    '2026-12-04', N'Sáng',  '08:00', '12:00', N'TKDH25-01',                 N'Thiết kế giao diện (web/app)',              NULL,                        1),
(8,  6,    N'Trần Minh Đức',     '2026-12-04', N'Chiều', '13:00', '17:00', N'UDPM24A-02',                N'Ngoại ngữ 2 - tiếng Nhật 2',                N'Chuyển từ P.511 1 buổi',   1),
(1,  NULL, N'Lê Duy Viên',       '2026-12-04', N'Chiều', '13:00', '17:00', N'CNOT26-01',                 N'Dung sai - Kỹ thuật đo',                    NULL,                        1),
(5,  NULL, N'Hoàng Thị Kim Dung','2026-12-04', N'Chiều', '13:00', '17:00', N'TKDH24-01',                 N'Thiết kế hồ sơ năng lực (portfolio)',       N'Chuyển lịch từ ST7 sang',  1),
(4,  NULL, N'Trần Thị Thu',      '2026-12-04', N'Chiều', '13:00', '15:15', N'TH25-01',                   N'Tiếng Hàn Nghe 4',                          N'Đã học vào 2/12',          1),
(12, NULL, N'Hoàng Phúc Trình',  '2026-12-04', N'Tối',   '18:30', '21:30', N'CNOT26-01LT',               N'Hệ thống điện - điện tử ô tô',              N'Dạy bù ngày 18/11',        1);
GO

-- 6.5. Đơn đăng ký sử dụng phòng mẫu
INSERT INTO dbo.DangKyPhong (PhongHocId, GiangVienId, NgaySuDung, Buoi, GioBatDau, GioKetThuc, TenLop, MonHoc, LyDo, GhiChu, TrangThai, LyDoTuChoi, NguoiDuyetId, NgayDuyet) VALUES
(3, 2, '2026-12-08', N'Chiều', '13:30', '16:30', N'UDPM23A-01', N'Thực hành triển khai và đào tạo phần mềm', N'Hướng dẫn đồ án nhóm 7',     N'Cần máy chiếu', N'ChoDuyet', NULL, NULL, NULL),
(7, 3, '2026-12-09', N'Chiều', '13:30', '17:00', N'UDPM23A-02', N'Thực hành triển khai và đào tạo phần mềm', N'Chấm tiến độ giai đoạn 2',   NULL,             N'DaDuyet',  NULL, 1,    GETDATE()),
(9, 4, '2026-12-10', N'Sáng',  '08:00', '11:30', N'UDPM24A-01', N'Quản trị dự án với Agile',                 N'Học bù',                     NULL,             N'TuChoi',   N'Phòng P.511-CG đang bảo trì điều hòa', 1, GETDATE());
GO

