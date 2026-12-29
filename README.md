<p align="center">
  <img src="QLPhongHoc_VietMy/wwwroot/images/logo-apc-full-red.png" alt="Trường Cao đẳng Việt Mỹ Hà Nội" width="260" />
</p>

<h1 align="center">Hệ thống Quản lý Phòng học — Trường Cao đẳng Việt Mỹ Hà Nội</h1>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 9.0" />
  <img src="https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4" alt="ASP.NET Core MVC" />
  <img src="https://img.shields.io/badge/EF%20Core-9.0-6B46C1" alt="EF Core 9.0" />
  <img src="https://img.shields.io/badge/SQL%20Server-2019%2B-CC2927?logo=microsoftsqlserver&logoColor=white" alt="SQL Server" />
  <img src="https://img.shields.io/badge/Bootstrap-5.3-7952B3?logo=bootstrap&logoColor=white" alt="Bootstrap 5.3" />
  <img src="https://img.shields.io/badge/Chart.js-4-FF6384?logo=chartdotjs&logoColor=white" alt="Chart.js" />
</p>

Ứng dụng web hỗ trợ tra cứu thời khóa biểu, tìm phòng học trống, đăng ký sử dụng phòng và quản lý trang thiết bị tập trung cho **4 cơ sở** (`Phúc diễn`, `Đinh lê`, `Cầu Giấy`, `Online`) của Trường Cao đẳng Việt Mỹ Hà Nội.

> Học phần: **Thực hành phát triển và đào tạo phần mềm** — **Đề tài 7 (Nhóm 4)**

---

## Mục lục

- [Tính năng chính](#tính-năng-chính)
- [Giao diện thực tế](#giao-diện-thực-tế)
- [Công nghệ sử dụng](#công-nghệ-sử-dụng)
- [Cấu trúc thư mục](#cấu-trúc-thư-mục)
- [Hướng dẫn cài đặt & chạy cục bộ](#hướng-dẫn-cài-đặt--chạy-cục-bộ)
- [Tài khoản dùng thử](#tài-khoản-dùng-thử)
- [Cơ sở dữ liệu](#cơ-sở-dữ-liệu)
- [Kiểm thử](#kiểm-thử)
- [Thành viên & Phân công](#thành-viên--phân-công)
- [Quy trình làm việc với Git](#quy-trình-làm-việc-với-git)
- [Tiến độ dự án](#tiến-độ-dự-án)

---

## Tính năng chính

| Vai trò | Chức năng |
| --- | --- |
| **Sinh viên** *(truy cập tự do, không cần đăng nhập)* | - Xem Thời khóa biểu dạng **lưới thẻ 2 cột** trực quan (badge giờ, lớp, môn, giảng viên, cơ sở, phòng, ghi chú đỏ)<br>- Thanh chọn ngày cố định 7 ngày (`Hôm nay - 5` → `Hôm nay + 1`, tự cập nhật mỗi ngày, khóa Chủ nhật)<br>- **Tra cứu phòng trống theo giờ hiện tại** (`Đang trống` / `Đang bận` / `Bảo trì`), lọc nhanh theo trạng thái, cơ sở & sức chứa<br>- **Xem chi tiết phòng đang bận** (lúc nào trống tiếp theo, giờ học, giảng viên, môn, lý do, thiết bị & đăng ký khi trống)<br>- Gửi đơn đăng ký phòng gọn nhẹ (cấp Mã đơn `#ID`) và tra cứu/hủy đơn bằng `Mã đơn + MSSV/Email` |
| **Giảng viên** *(cần đăng nhập)* | - Xem TKB lịch dạy cá nhân (lưới tuần hoặc thẻ theo ngày) và chuyển nhanh sang lịch toàn trường<br>- Tra cứu phòng trống theo giờ hiện tại & gửi đơn đăng ký phòng trực tiếp<br>- Theo dõi lịch sử, lý do từ chối và hủy đơn đang chờ duyệt<br>- Xem hồ sơ cá nhân và đổi mật khẩu |
| **Quản trị viên (Admin)** | - Quản lý tài khoản người dùng (thêm, sửa, phân quyền, khóa/mở khóa & **Import danh sách giảng viên từ CSV UTF-8**)<br>- Quản lý danh sách **30 phòng học** theo 4 cơ sở & trạng thái (`Hoạt động` / `Bảo trì`)<br>- Quản lý trang thiết bị từng phòng (số lượng, tình trạng `Tốt` / `Đang sửa chữa` / `Hỏng` & **hộp thoại gọi thợ sửa chữa nhanh** qua Zalo/SMS/Điện thoại)<br>- Quản lý lịch học/lịch phòng (hỗ trợ lớp ghép, tự động chặn trùng phòng & trùng giảng viên)<br>- Duyệt / từ chối đơn đăng ký (tự ghi vào `LichPhong` khi duyệt, đồng bộ 2 chiều khi sửa hoặc xóa dòng lịch)<br>- Thống kê sử dụng phòng theo Tuần / Tháng / Năm, theo dõi thiết bị sự cố và xuất báo cáo CSV (UTF-8 mở chuẩn tiếng Việt trên Excel) |

**Điểm nổi bật về giao diện & trải nghiệm:**
- **Tự động đồng bộ dữ liệu thật từ trường:** Tiến trình chạy nền `VietMyScheduleSyncBackgroundService` tự động đồng bộ lịch học, phòng học và danh sách giảng viên từ API công khai của `lichhoc.vietmycollege.com` mỗi `3` giờ (chống trùng phòng, chuẩn hóa Unicode NFC, bảo toàn lịch từ đơn đã duyệt `DangKyPhongId IS NOT NULL`).
- **Phân trang `#449` đặt ở đầu danh sách** trên `/Timetable`, `/Timetable/AvailableRooms`, `/Rooms`, `/Users`, `/Equipments`, `/Schedules` (tự ẩn khi chỉ có 1 trang).
- **Trang Đăng nhập** nền ảnh toàn cảnh tòa nhà trường Cao đẳng Việt Mỹ Hà Nội, gọn sạch (không lộ tài khoản mẫu trên giao diện).
- Hỗ trợ chuyển đổi chế độ **Sáng / Tối** (tự lưu trong `localStorage`, đồng bộ màu biểu đồ Chart.js; trên máy tính di chuột vào nút Sáng/Tối để kéo **đèn dây `#465`**).
- Bộ chữ **`Be Vietnam Pro`** sắc nét cho tiếng Việt, độ tương phản chuẩn WCAG, hiệu ứng **Skeleton shimmer** khi chờ tải thật (`> 150ms`), Responsive mobile (`390×844`) và hộp thoại xác nhận dùng chung (`#confirmModal`).

---

## Giao diện thực tế

| Đăng nhập hệ thống (SV không cần đăng nhập) | Thời khóa biểu Sinh viên (7 ngày cố định) |
| :---: | :---: |
| ![Đăng nhập](Documents/Screenshots/01_login.png) | ![Thời khóa biểu Sinh viên](Documents/Screenshots/02_timetable_sv.png) |

| Tra cứu phòng học trống | Tra cứu & hủy đơn đăng ký của Sinh viên |
| :---: | :---: |
| ![Tra cứu phòng trống](Documents/Screenshots/03_available_rooms.png) | ![Tra cứu đơn đăng ký](Documents/Screenshots/04_booking_track.png) |

| Thống kê Admin (Chế độ Tối — Chart.js) | Giao diện trên điện thoại (`390×844`) |
| :---: | :---: |
| ![Thống kê Admin Dark Mode](Documents/Screenshots/05_admin_statistics_dark.png) | <img src="Documents/Screenshots/06_mobile_timetable.png" alt="Mobile Timetable" width="240" /> |

<details>
<summary><b>Xem thêm sơ đồ Use Case tổng quát & Sitemap điều hướng</b></summary>

#### Biểu đồ Use Case tổng quát
![Use Case tổng quát](Documents/Giai_doan_1_Phan_tich/UC_Tong_Quat_Chuan.jpg)

#### Sơ đồ cấu trúc trang (Sitemap)
![Sitemap](Documents/Giai_doan_2_Thiet_ke/So_do_Sitemap.jpg)

</details>

---

## Công nghệ sử dụng

- **Backend:** ASP.NET Core MVC (`.NET 9.0`), Entity Framework Core (`9.0.0`), Cookie Authentication & Role-based Authorization
- **Frontend:** Razor Views, Bootstrap `5.3.3`, Bootstrap Icons, Chart.js, JavaScript (ES6+), CSS Variables (Light/Dark theme)
- **Database:** Microsoft SQL Server
- **Thiết kế & Quản lý dự án:** Figma (Wireframe & Prototype), Git / GitHub, Google Sheets

---

## Cấu trúc thư mục

```text
quan_ly_phong_hoc/
├── Database/
│   └── database_ql_phong_hoc.sql          # Script tạo bảng, khóa ngoại, index & dữ liệu mẫu
├── Diagrams/
│   ├── So_do_Phan_Ra_Chuc_Nang.jpg        # Sơ đồ phân rã chức năng
│   ├── So_do_Class_Diagram.jpg            # Sơ đồ lớp thực thể
│   ├── So_do_Activity_Diagram.jpg         # Sơ đồ hoạt động
│   └── So_do_Sequence_Diagram.jpg         # Sơ đồ tuần tự
├── Documents/
│   ├── Giai_doan_1_Phan_tich/             # Tài liệu & sơ đồ phân tích yêu cầu
│   ├── Giai_doan_2_Thiet_ke/              # Tài liệu thiết kế, ERD, Sitemap, Class M-V-C
│   ├── Giai_doan_4_Kiem_thu/              # Bảng 31 Test Case, Bug Log & Test Report (.xlsx)
│   └── Screenshots/                       # Ảnh chụp giao diện thực tế dùng cho README
├── QLPhongHoc_VietMy/                     # Mã nguồn ASP.NET Core MVC
│   ├── Controllers/                       # Account, Home, Users, Rooms, Equipments, Schedules, Bookings, Timetable, Statistics
│   ├── Data/                              # ApplicationDbContext & DbSeeder
│   ├── Models/                            # NguoiDung, PhongHoc, TrangThietBi, LichPhong, DangKyPhong, ViewModels
│   ├── Services/                          # VietMyScheduleSyncService & BackgroundService (đồng bộ API trường mỗi 3 giờ)
│   ├── Views/                             # Giao diện Razor theo từng module, Shared/_Layout.cshtml & _RepairContactModal.cshtml
│   ├── wwwroot/                           # CSS, JS (phân trang #449, đèn kéo #465, skeleton), logo & ảnh trường
│   ├── appsettings.json                   # Chuỗi kết nối SQL Server & cấu hình API đồng bộ lịch trường
│   └── QLPhongHoc_VietMy.csproj
├── QLPhongHoc_VietMy.sln
└── README.md
```

---

## Hướng dẫn cài đặt & chạy cục bộ

### 1. Yêu cầu môi trường
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- Microsoft SQL Server (Express / Developer / LocalDB)
- Trình duyệt hiện đại (Chrome, Edge, Brave, Firefox)

### 2. Clone mã nguồn
```bash
git clone https://github.com/pengzaiyn/quan_ly_phong_hoc.git
cd quan_ly_phong_hoc
```

### 3. Khởi tạo cơ sở dữ liệu
Chạy file `Database/database_ql_phong_hoc.sql` bằng SQL Server Management Studio (SSMS) hoặc `sqlcmd`:
```bash
sqlcmd -S localhost -E -f 65001 -i Database/database_ql_phong_hoc.sql
```
*(Script tự động tạo database `QLPhongHoc_VietMy`, đủ 5 bảng, khóa ngoại, index và dữ liệu mẫu.)*

### 4. Kiểm tra chuỗi kết nối
Mở `QLPhongHoc_VietMy/appsettings.json` và chỉnh lại `DefaultConnection` nếu tên server SQL trên máy bạn khác `localhost`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=QLPhongHoc_VietMy;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "VietMyScheduleApi": {
    "BaseUrl": "https://script.google.com/macros/s/AKfycbzVsNkv664Z1M9cM87C6nn3yRNvGEdKa5MJNHHF_GroYtea2TAd_JzPpK7yu072V-eVyA/exec",
    "SyncIntervalMinutes": 180
  }
}
```

### 5. Chạy ứng dụng
```bash
cd QLPhongHoc_VietMy
dotnet restore
dotnet run
```
Sau khi khởi động, mở trình duyệt tại địa chỉ hiển thị trên terminal (mặc định `http://localhost:5259`).

---

## Tài khoản dùng thử

| Vai trò | Tên đăng nhập / Mã số | Mật khẩu | Ghi chú |
| --- | --- | --- | --- |
| **Sinh viên** | *Không cần đăng nhập* | — | Mở trực tiếp `/` để xem TKB, phòng trống, gửi & tra cứu đơn |
| **Quản trị viên (Admin)** | `ADMIN` | `123456` | Toàn quyền quản trị hệ thống |
| **Giảng viên** | `GV002` | `123456` | Xem TKB lịch dạy cá nhân, đăng ký phòng |

---

## Cơ sở dữ liệu

| Bảng | Mô tả |
| --- | --- |
| `NguoiDung` | Tài khoản **Admin** (`2`) và **Giảng viên** (`77+` đồng bộ thật `GV001`–`GV077` từ lịch trường) |
| `PhongHoc` | Danh sách **`30` phòng học** theo 4 cơ sở (`Phúc diễn`, `Dinhle`, `Cầu Giấy`, `Online`), sức chứa, trạng thái |
| `TrangThietBi` | Thiết bị trong từng phòng (số lượng, tình trạng `Tốt` / `Đang sửa chữa` / `Hỏng`) |
| `DangKyPhong` | Đơn đăng ký phòng của GV (liên kết `NguoiDangKyId`) và SV không đăng nhập (`TenNguoiDangKy`, `MaNguoiDangKy`, `LienHe`) |
| `LichPhong` | Nguồn dữ liệu lịch sử dụng phòng duy nhất (bao gồm lịch cố định và lịch sinh tự động từ đơn đã duyệt) |

![Sơ đồ ERD cơ sở dữ liệu QLPhongHoc_VietMy](Documents/Giai_doan_2_Thiet_ke/So_do_ERD.jpg)

---

## Kiểm thử

Toàn bộ kết quả kiểm thử chức năng, phân quyền, giao diện Sáng/Tối, Responsive mobile (`390×844`) và đồng bộ dữ liệu được lưu tại:
- [`Documents/Giai_doan_4_Kiem_thu/QLPhongHoc_Test_Cases_Report.xlsx`](Documents/Giai_doan_4_Kiem_thu/QLPhongHoc_Test_Cases_Report.xlsx)

| Tổng số Test Case | Pass | Fail | Blocked | Tỷ lệ đạt |
| :---: | :---: | :---: | :---: | :---: |
| **31** | **31** | **0** | **0** | **100%** |

---

## Thành viên & Phân công

| Họ và tên | MSSV | GitHub | Vai trò & Module phụ trách |
| --- | --- | --- | --- |
| **Nguyễn Thị Phương Anh** | `61112420686` | [@phuonganhhh528-afk](https://github.com/phuonganhhh528-afk) | **Nhóm trưởng** — Thiết kế CSDL, xác thực, phân quyền, quản lý User & khung giao diện chung |
| **Nguyễn Hữu Bằng** | `61112420027` | [@pengzaiyn](https://github.com/pengzaiyn) | Wireframe/Figma, quản lý Phòng học, Trang thiết bị, Đăng ký & Duyệt đơn phòng |
| **Nguyễn Ngọc Đạt** | `61112420252` | [@datnguyen343](https://github.com/datnguyen343) | Sơ đồ UML, Cập nhật lịch phòng, Thời khóa biểu, Tra cứu phòng trống & Thống kê |

---

## Quy trình làm việc với Git

1. Cập nhật nhánh `main`:
   ```bash
   git checkout main
   git pull origin main
   ```
2. Tạo hoặc chuyển sang nhánh tính năng riêng:
   ```bash
   git checkout -b feat/ten-tinh-nang
   ```
3. Kiểm tra code & build trước khi commit:
   ```bash
   dotnet build QLPhongHoc_VietMy/QLPhongHoc_VietMy.csproj
   ```
4. Commit (ghi chú ngắn gọn, rõ ràng bằng tiếng Việt) và đẩy nhánh lên GitHub:
   ```bash
   git add <duong-dan-file>
   git commit -m "Mô tả ngắn gọn thay đổi"
   git push -u origin feat/ten-tinh-nang
   ```
5. Tạo Pull Request vào nhánh `main` trên GitHub để review và merge.

---

## Tiến độ dự án

- [x] **Giai đoạn 1** — Phân tích yêu cầu & Use Case
- [x] **Giai đoạn 2** — Thiết kế CSDL, UML & Wireframe Figma
- [x] **Giai đoạn 3** — Xây dựng ứng dụng web ASP.NET Core MVC
- [x] **Giai đoạn 4** — Kiểm thử hệ thống (`31/31 Pass`) & sửa lỗi
- [ ] **Giai đoạn 5** — Triển khai (Hosting `.NET`, Domain, cấu hình DB)
- [ ] **Giai đoạn 6** — Đào tạo, chuyển giao & hoàn thiện báo cáo
