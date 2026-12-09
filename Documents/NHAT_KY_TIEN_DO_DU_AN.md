# NHẬT KÝ TIẾN ĐỘ DỰ ÁN — ĐỀ TÀI 7

**Môn học:** Thực hành phát triển và đào tạo phần mềm  
**Đề tài 7:** Xây dựng ứng dụng web quản lý phòng học trường Cao đẳng Việt Mỹ  
**Nhóm 4 — Thành viên:**
- **Nguyễn Thị Phương Anh** (`61112420686`) — *Nhóm trưởng*
- **Nguyễn Hữu Bằng** (`61112420027`)
- **Nguyễn Ngọc Đạt** (`61112420252`)

**Các liên kết quan trọng:**
- **Google Docs (Báo cáo khởi động):** https://docs.google.com/document/d/1OvSthONu-0EK4Ro0Rfo9wBCiLkyoXOQZHiVlO4ZNQUU/edit?tab=t.0
- **Figma Prototype (11 màn hình Wireframe):** https://www.figma.com/design/JAvLH7czrK4SlOrKSd0NZD/Qu%E1%BA%A3n-l%C3%BD-ph%C3%B2ng-h%E1%BB%8Dc?node-id=0-1&p=f&t=gtDi6rdGolSmClIo-0
- **Trang lịch học trường (tham chiếu cấu trúc & Seed Data):** https://lichhoc.vietmycollege.com/
- **GitHub (cần xác nhận lại link chính xác):** `https://github.com/pengzaivn/quan_ly_phong_hoc.git` *(hiện local `d:\de_tai_7` đang trỏ `origin` tới `https://github.com/Kenn206/de_tai_7.git`, tài khoản Git trên máy là `pengzaiyn`)*

---

## 1. Những việc ĐÃ HOÀN THÀNH

### 1.1. Khởi động dự án & Kế hoạch thực hiện
- Chốt đầy đủ nội dung theo mẫu slide giảng viên (đối tượng sử dụng, chức năng chính, công nghệ, môi trường Git/Trello/Google Sheets, chia nhỏ việc cho từng thành viên đến **29/01/2027**).
- Đã tách rõ **1.1. Mục tiêu dự án** và **1.2. Phạm vi dự án** để sửa theo nhận xét của thầy trên Google Sheet.

### 1.2. Giai đoạn 1 — Phân tích (`UseCase`, hạn trước 11/12/2026) — ĐÃ XONG
- `Giai_doan_1_Phan_tich_UseCase.docx`: Đầy đủ 3 phần (Bằng – Đạt – Phương Anh: khảo sát nghiệp vụ, phân rã chức năng, đặc tả chi tiết UC01–UC11).
- `So_do_UseCase_Tong_Quat.jpg`: Sơ đồ Use Case tổng quát (3 tác nhân: Sinh viên, Giảng viên, Người quản trị; 11 Use Case UC01–UC11).
- `So_do_Phan_Ra_Chuc_Nang.jpg`: Sơ đồ phân rã chức năng (4 nhóm chính, 14 chức năng con).

### 1.3. Giai đoạn 2 — Thiết kế (`Database, Class, GUI`, hạn trước 18/12/2026) — ĐÃ XONG NỘI DUNG & FILE
- `Giai_doan_2_Ke_hoach_va_Cau_truc_Truong.md`: Ghi chú cấu trúc thực tế từ `lichhoc.vietmycollege.com` (`CoSo`, `Buoi`, `GioBatDau/KetThuc`, lớp ghép, `GhiChu`).
- **Phần của Nguyễn Thị Phương Anh (Database):**
  - `database_ql_phong_hoc.sql`: Script SQL Server tạo CSDL `QLPhongHoc_VietMy` gồm 5 bảng (`NguoiDung`, `PhongHoc`, `TrangThietBi`, `LichHoc`, `DangKyPhong`), khóa ngoại, index và Seed Data thật từ trường.
  - `So_do_ERD.jpg`: Ảnh sơ đồ ERD 5 bảng.
- **Phần của Nguyễn Ngọc Đạt (UML):**
  - `So_do_Class_Diagram.jpg`: Sơ đồ lớp 5 thực thể.
  - `So_do_Activity_Diagram.jpg`: Sơ đồ hoạt động (3 swimlane: Giảng viên – Hệ thống – Admin).
  - `So_do_Sequence_Diagram.jpg`: Sơ đồ tuần tự (Tìm phòng trống, Đăng ký, Duyệt đơn).
- **Phần của Nguyễn Hữu Bằng (GUI / Figma):**
  - Thư mục `wireframes_svg/`: 11 màn hình Wireframe `1440×900` (`01_Dang_Nhap.svg` đến `11_Admin_Thong_Ke.svg`).
  - Đã đưa 11 màn hình lên Figma và nối xong Prototype (`Flow 1` từ Đăng nhập, `Flow 2` luồng Admin).
- **File Word tổng hợp:** `Giai_doan_2_Thiet_ke.docx` *(đã có đủ text & từ điển dữ liệu, chỉ cần chèn thêm 4 ảnh sơ đồ)*.

### 1.4. Chuẩn bị Giai đoạn 3 (`Code & Chia Git`, hạn trước 08/01/2027)
- `Giai_doan_3_Ke_hoach_Code_va_Chia_Git.md`: Đã lập sẵn kế hoạch chia nhánh (`main`, `dev`, `feature/phuong-anh-auth-users`, `feature/huu-bang-rooms-booking`, `feature/ngoc-dat-schedule-stats`) và danh sách Controller/View cho từng bạn để thầy chấm Git.

### 1.5. Quy tắc dự án
- `AGENTS.md`: Đã thiết lập Workspace Rule bắt buộc đọc và cập nhật `NHAT_KY_TIEN_DO_DU_AN.md` sau mỗi lần hoàn thành công việc, đồng thời bảo vệ thư mục backup `không sửa File word trong đây nha\`.

---

## 2. Những việc ĐANG CHỜ / TIẾP THEO

1. **Chèn ảnh & đóng Word:** Chèn 4 ảnh sơ đồ (`So_do_ERD.jpg`, `So_do_Class_Diagram.jpg`, `So_do_Activity_Diagram.jpg`, `So_do_Sequence_Diagram.jpg`) vào `Giai_doan_2_Thiet_ke.docx` và đóng Word.
2. **Bằng chứng SQL Server:** Chạy `database_ql_phong_hoc.sql` trên SSMS, chụp ảnh Database Diagram + kết quả `SELECT` dữ liệu mẫu.
3. **Đẩy thư mục `Documents/` lên GitHub:** Xác nhận lại repo đúng (`pengzaivn/quan_ly_phong_hoc` hay `pengzaiyn/...` hay `Kenn206/de_tai_7`), gom tài liệu Phân tích & Thiết kế vào thư mục `Documents/` rồi commit & push theo yêu cầu của thầy.
4. **Giai đoạn 3 (trước 08/01/2027):** Code ASP.NET Core MVC (.NET 8) theo đúng phân công từng nhánh Git.
5. **Giai đoạn 4 (trước 15/01/2027):** Lập Test Case trên Google Sheets, Test Report, Fix bug.
6. **Giai đoạn 5 (trước 22/01/2027):** Đăng ký Hosting (.NET) + Domain, cấu hình DB và Deploy web.
7. **Giai đoạn 6 (29/01/2027):** Hoàn thiện 5 tài liệu chuyển giao & Báo cáo dự án.

