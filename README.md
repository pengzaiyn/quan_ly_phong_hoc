# Quản lý phòng học

Dự án Quản lý phòng học.

## Quy trình làm việc với Git

1. Cập nhật nhánh `main`:
   ```bash
   git checkout main
   git pull origin main
   ```
2. Tạo nhánh mới cho tính năng hoặc sửa lỗi:
   ```bash
   git checkout -b feat/ten-tinh-nang
   ```
3. Commit và đẩy nhánh lên GitHub:
   ```bash
   git add .
   git commit -m "feat: mo ta ngan gon"
   git push -u origin feat/ten-tinh-nang
   ```
4. Tạo Pull Request vào nhánh `main` trên GitHub để thành viên khác review và merge.

