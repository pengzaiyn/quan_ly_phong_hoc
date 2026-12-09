# GHI CHÚ THIẾT KẾ GIAI ĐOẠN 2 — ĐỀ TÀI 7
**Đề tài:** Xây dựng ứng dụng web quản lý phòng học trường Cao đẳng Việt Mỹ  
**Tham chiếu dữ liệu thực tế:** `https://lichhoc.vietmycollege.com/` (dữ liệu ngày 04/12/2026)

---

## 1. Cấu trúc thực tế từ trang Thời Khóa Biểu của trường (`lichhoc.vietmycollege.com`)

- **Bộ lọc tìm kiếm trên web trường:**
  - Chọn **Ngày** (7 ngày gần nhất / Hôm nay).
  - **Cơ sở:** `Phúc diễn`, `Dinhle` (Đinh Lễ), `Cầu Giấy`, `Online`.
  - **Buổi:** `SÁNG`, `CHIỀU`, `TỐI`.
  - **Từ khóa tìm kiếm:** Lớp, môn học, giảng viên.
- **Các trường thông tin của một lịch học:**
  1. **Giờ học / Ca:** Khung giờ linh hoạt theo buổi:
     - *Sáng:* `7:30 - 11:30`, `8:00 - 12:00`, `7:30 - 8:15`, `8:00 - 11:15`
     - *Chiều:* `13:00 - 17:00`, `13:00 - 15:15`
     - *Tối:* `18:30 - 21:30`, `19:00 - 22:30`
  2. **Lớp:** Hỗ trợ lớp đơn hoặc ghép lớp (vd: `UDPM24A-01`, `UDPM23A-01,UDPM23A-02`, `CNOT K25 -01 + CNOT K23A`).
  3. **Môn học:** Vd: `Thực hành triển khai và đào tạo phần mềm`, `Quản trị dự án với Agile`, `Thiết kế giao diện (web/app)`...
  4. **Giảng viên:** Vd: `Nguyễn Thu Hằng`, `Lưu Thị Thảo`, `Lại Minh Vương`...
  5. **Cơ sở:** `Phúc diễn`, `Dinhle`, `Cầu Giấy`, `Online`.
  6. **Phòng học:** Vd: `P.101 - PD`, `P.102 - PD`, `P.207-DL`, `P.219-DL`, `P.220-DL`, `P.P.máy tính 1`, `P.509-CG`, `P.Hội trường`, `P.Công viên CG`, `Online`.
  7. **Ghi chú (tùy chọn):** Vd: `Lịch tăng cường`, `Chuyển từ P.511 1 buổi`, `Chuyển lịch từ ST7 sang`, `Dạy bù ngày 18/11`, hoặc link Zoom khi học Online.

---

## 2. Các điểm thiết kế lại cho khớp 100% với web trường

1. **Thêm trường `CoSo` cho bảng `PhongHoc`** (`Phúc diễn`, `Dinhle`, `Cầu Giấy`, `Online`).
2. **Quản lý lịch theo `Buoi` (`Sáng` / `Chiều` / `Tối`) + `GioBatDau` + `GioKetThuc`:** Kiểm tra trùng lịch theo giao khoảng thời gian (`Start1 < End2 AND Start2 < End1`) thay vì chỉ khóa cứng 1 ca cố định.
3. **Hỗ trợ Lớp ghép & `GhiChu`** trong bảng `LichHoc` và `DangKyPhong`.
4. **Dùng dữ liệu thật từ web trường làm `Seed Data`** nạp vào SQL Server (không crawl trực tiếp khi chạy app để tránh lỗi CORS/đổi giao diện).

---

## 3. Các đầu việc cần làm ở Giai đoạn 2 (Thiết kế — trước 18/12/2026)

- **Phần của Nguyễn Thị Phương Anh:**
  - Sơ đồ **ERD** (ảnh) & Sơ đồ quan hệ bảng SQL Server.
  - **Từ điển dữ liệu** chi tiết các bảng (`NguoiDung`, `PhongHoc`, `TrangThietBi`, `LichHoc`, `DangKyPhong`...).
  - File **`.sql` (SQL Server)** tạo bảng + khóa ngoại + **Seed Data thật** từ trang lịch học của trường.
- **Phần của Nguyễn Ngọc Đạt:**
  - **Class Diagram** (ảnh + mô tả các lớp Entity/Model).
  - **Activity Diagram** & **Sequence Diagram** (ảnh + mô tả cho các luồng: Đăng nhập, Đăng ký phòng, Duyệt đơn, Cập nhật lịch học).
- **Phần của Nguyễn Hữu Bằng:**
  - **GUI / Mockup trên Figma** (đã hoàn thành bộ 11 màn hình Wireframe + nối dây Prototype `Flow 1` & `Flow 2` tại `d:\de_tai_7\wireframes_svg\`).
  - **Link Figma:** https://www.figma.com/design/JAvLH7czrK4SlOrKSd0NZD/Qu%E1%BA%A3n-l%C3%BD-ph%C3%B2ng-h%E1%BB%8Dc?node-id=0-1&p=f&t=gtDi6rdGolSmClIo-0
- **Tổng hợp:**
  - Xuất file Word **`Giai_doan_2_Thiet_ke.docx`** tổng hợp đầy đủ cả 3 phần trên.

