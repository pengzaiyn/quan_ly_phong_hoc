# KẾ HOẠCH GIAI ĐOẠN 3: XÂY DỰNG HỆ THỐNG (CODE & CHIA GIT)

**Đề tài 7:** Xây dựng ứng dụng web quản lý phòng học trường Cao đẳng Việt Mỹ  
**Hạn hoàn thành (theo kế hoạch):** Trước **08/01/2027**  
**Công nghệ:** C#, ASP.NET Core MVC (.NET 8), Entity Framework Core, Microsoft SQL Server (`QLPhongHoc_VietMy`), HTML5, CSS3, Bootstrap 5, JavaScript, Chart.js.

---

## 1. Quy tắc làm việc Git / GitHub (để giảng viên chấm điểm từng thành viên)

- **Cấu trúc nhánh:**
  - `main`: Mã nguồn ổn định dùng để deploy/demo.
  - `dev`: Nhánh tích hợp chung của cả nhóm.
  - Nhánh cá nhân theo module:
    - `feature/phuong-anh-auth-users` (**Nguyễn Thị Phương Anh**)
    - `feature/huu-bang-rooms-booking` (**Nguyễn Hữu Bằng**)
    - `feature/ngoc-dat-schedule-stats` (**Nguyễn Ngọc Đạt**)
- **Lưu ý quan trọng:**
  - Mỗi bạn **bắt buộc dùng đúng tài khoản GitHub cá nhân** (`git config user.name` và `user.email`) khi commit để lịch sử Git ghi nhận đúng đóng góp của từng người.
  - Chia nhỏ commit theo từng chức năng (vd: `feat(auth): add login and role authorization`, `feat(rooms): add CRUD PhongHoc`, `feat(schedule): add overlap check`).
  - Xong phần nào tạo **Pull Request** merge từ nhánh `feature/...` vào `dev`.

---

## 2. Phân công Code Modules cho 3 thành viên

### 2.1. Nguyễn Thị Phương Anh (`feature/phuong-anh-auth-users`)
- **Khởi tạo nền tảng dự án:**
  - Tạo project **ASP.NET Core MVC (.NET 8)**.
  - Cấu hình `appsettings.json` kết nối SQL Server (`QLPhongHoc_VietMy`), tạo `ApplicationDbContext` (EF Core) và 5 Models (`NguoiDung`, `PhongHoc`, `TrangThietBi`, `LichHoc`, `DangKyPhong`).
  - Cấu hình Layout chung (Sidebar + Topbar theo Wireframe Figma, Bootstrap 5).
- **Module Xác thực & Phân quyền:**
  - `AccountController` + Views (`Login`, `AccessDenied`, `Profile`, `ChangePassword`).
  - Sử dụng Cookie Authentication + `[Authorize(Roles = "Admin,GiangVien,SinhVien")]`.
- **Module Quản lý User (Admin):**
  - `UsersController` + Views: Danh sách, tìm kiếm/lọc theo vai trò & trạng thái, Thêm mới, Sửa, Phân quyền, Khóa/Mở khóa tài khoản.

---

### 2.2. Nguyễn Hữu Bằng (`feature/huu-bang-rooms-booking`)
- **Module Quản lý Phòng học (Admin):**
  - `RoomsController` + Views: Danh sách phòng lọc theo **Cơ sở** (`Phúc diễn`, `Dinhle`, `Cầu Giấy`, `Online`) và Trạng thái (`Hoạt động` / `Bảo trì`), Thêm/Sửa phòng, đổi trạng thái.
- **Module Quản lý Trang thiết bị theo phòng (Admin):**
  - `EquipmentsController` + Views: Xem thiết bị theo từng phòng, Thêm/Sửa/Xóa thiết bị, cập nhật số lượng và tình trạng (`Tot`, `Hong`, `DangSuaChua`).
- **Module Đăng ký & Duyệt phòng học:**
  - **Giảng viên (`BookingsController`):** Tạo đơn đăng ký phòng theo Ngày, Buổi, `GioBatDau`–`GioKetThuc`, Lớp/Môn, Lý do; kiểm tra trùng khoảng giờ với `LichHoc` và `DangKyPhong (DaDuyet)`; xem lịch sử đơn (`ChoDuyet` / `DaDuyet` / `TuChoi` / `DaHuy`) và Hủy đơn khi còn `ChoDuyet`.
  - **Admin (`ApproveBookingsController` hoặc action trong `BookingsController`):** Xem danh sách đơn chờ duyệt, kiểm tra trùng lịch lần cuối trước khi **Duyệt**, hoặc **Từ chối** kèm lý do.

---

### 2.3. Nguyễn Ngọc Đạt (`feature/ngoc-dat-schedule-stats`)
- **Module Cập nhật Lịch học tại phòng (Admin):**
  - `SchedulesController` + Views: Thêm/Sửa/Xóa lịch học (hỗ trợ lớp ghép & ghi chú giống `lichhoc.vietmycollege.com`); tự động kiểm tra **trùng phòng** và **trùng giảng viên** theo giao khoảng giờ (`Start1 < End2 AND Start2 < End1`).
- **Module Tra cứu Lịch học & Phòng trống (SV, GV):**
  - `TimetableController` (hoặc `HomeController`):
    - Xem lịch học (lọc theo Ngày/Tuần, Cơ sở, Buổi `Sáng/Chiều/Tối`, Phòng, Lớp, Môn, Giảng viên) + xem chi tiết thiết bị phòng.
    - Tra cứu phòng trống theo Ngày, Buổi, khung giờ, Loại phòng, Sức chứa tối thiểu (kèm nút **Đăng ký ngay** chuyển sang form của Bằng cho GV).
- **Module Thống kê & Báo cáo (Admin):**
  - `StatisticsController` + Views:
    - Thống kê tình hình sử dụng phòng theo **Tuần / Tháng / Năm**.
    - Top phòng sử dụng nhiều nhất, tổng số lượt sử dụng (vẽ biểu đồ bằng **Chart.js**).
    - Thống kê tỷ lệ tình trạng trang thiết bị (`Tốt / Đang sửa / Hỏng`) và danh sách phòng có thiết bị sự cố.

---

## 3. Thứ tự phối hợp khi bắt đầu Code
1. **Bước 1:** Phương Anh khởi tạo project + `DbContext` + Models + Login + Layout chung, push lên `dev`.
2. **Bước 2:** Bằng và Đạt cùng pull `dev` về, tách ra 2 nhánh riêng để code song song (không đụng file của nhau vì khác Controller & View).
3. **Bước 3:** Ghép lại vào `dev` → test luồng liên thông (tìm phòng trống → đăng ký → duyệt → hiện lên lịch & thống kê).

