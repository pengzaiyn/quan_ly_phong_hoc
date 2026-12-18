using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize]
public class BookingsController : Controller
{
    private readonly ApplicationDbContext _db;

    public BookingsController(ApplicationDbContext db)
    {
        _db = db;
    }

    private int GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }

    private async Task<bool> IsRoomBusyAsync(int phongHocId, DateTime ngay, TimeSpan start, TimeSpan end)
    {
        return await _db.LichPhongs.AnyAsync(l =>
            l.PhongHocId == phongHocId &&
            l.NgayHoc == ngay.Date &&
            l.GioBatDau < end &&
            start < l.GioKetThuc);
    }

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpGet]
    public async Task<IActionResult> Create(int? phongHocId, DateTime? ngay, string? buoi, string? gioBatDau, string? gioKetThuc)
    {
        ViewBag.PhongHocs = await _db.PhongHocs
            .Where(p => p.TrangThai == "HoatDong")
            .OrderBy(p => p.CoSo)
            .ThenBy(p => p.MaPhong)
            .ToListAsync();

        var start = TimeSpan.TryParse(gioBatDau, out var s) ? s : new TimeSpan(7, 30, 0);
        var end = TimeSpan.TryParse(gioKetThuc, out var e) ? e : new TimeSpan(11, 30, 0);

        return View(new DangKyPhong
        {
            PhongHocId = phongHocId ?? 0,
            NgaySuDung = ngay ?? DateTime.Today,
            Buoi = string.IsNullOrWhiteSpace(buoi) ? "Sáng" : buoi,
            GioBatDau = start,
            GioKetThuc = end
        });
    }

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DangKyPhong model)
    {
        var userId = GetCurrentUserId();
        model.NguoiDangKyId = userId;
        ModelState.Remove(nameof(DangKyPhong.TrangThai));

        if (model.PhongHocId <= 0)
            ModelState.AddModelError(nameof(DangKyPhong.PhongHocId), "Vui lòng chọn phòng học.");

        if (model.NgaySuDung.Date < DateTime.Today)
            ModelState.AddModelError(nameof(DangKyPhong.NgaySuDung), "Không thể đăng ký ngày trong quá khứ.");

        if (model.GioKetThuc <= model.GioBatDau)
            ModelState.AddModelError(nameof(DangKyPhong.GioKetThuc), "Giờ kết thúc phải lớn hơn giờ bắt đầu.");

        var room = await _db.PhongHocs.FindAsync(model.PhongHocId);
        if (room == null || room.TrangThai != "HoatDong")
            ModelState.AddModelError(nameof(DangKyPhong.PhongHocId), "Phòng học hiện không hoạt động hoặc đang bảo trì.");

        if (ModelState.IsValid && await IsRoomBusyAsync(model.PhongHocId, model.NgaySuDung, model.GioBatDau, model.GioKetThuc))
            ModelState.AddModelError("", "Phòng học đã có lịch trong khung giờ này. Vui lòng chọn phòng hoặc giờ khác.");

        if (!ModelState.IsValid)
        {
            ViewBag.PhongHocs = await _db.PhongHocs
                .Where(p => p.TrangThai == "HoatDong")
                .OrderBy(p => p.CoSo)
                .ThenBy(p => p.MaPhong)
                .ToListAsync();
            return View(model);
        }

        model.TrangThai = "ChoDuyet";
        model.NgayTao = DateTime.Now;
        _db.DangKyPhongs.Add(model);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã gửi đơn đăng ký sử dụng phòng thành công. Vui lòng chờ Quản trị viên duyệt.";
        return RedirectToAction(nameof(MyBookings));
    }

    [Authorize(Roles = "SinhVien,GiangVien")]
    public async Task<IActionResult> MyBookings(string? trangThai)
    {
        var userId = GetCurrentUserId();
        var query = _db.DangKyPhongs
            .Include(d => d.PhongHoc)
            .Where(d => d.NguoiDangKyId == userId);

        if (!string.IsNullOrWhiteSpace(trangThai))
            query = query.Where(d => d.TrangThai == trangThai);

        ViewBag.TrangThai = trangThai;
        var list = await query.OrderByDescending(d => d.NgayTao).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = GetCurrentUserId();
        var item = await _db.DangKyPhongs.FirstOrDefaultAsync(d => d.Id == id && d.NguoiDangKyId == userId);
        if (item == null) return NotFound();

        if (item.TrangThai != "ChoDuyet")
        {
            TempData["Error"] = "Chỉ có thể hủy đơn đang ở trạng thái Chờ duyệt.";
            return RedirectToAction(nameof(MyBookings));
        }

        item.TrangThai = "DaHuy";
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã hủy đơn đăng ký phòng.";
        return RedirectToAction(nameof(MyBookings));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(string? trangThai = "ChoDuyet")
    {
        var query = _db.DangKyPhongs
            .Include(d => d.PhongHoc)
            .Include(d => d.NguoiDangKy)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "All")
            query = query.Where(d => d.TrangThai == trangThai);

        ViewBag.TrangThai = trangThai;
        var list = await query.OrderByDescending(d => d.NgayTao).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveConfirm(int id)
    {
        var item = await _db.DangKyPhongs
            .Include(d => d.PhongHoc)
            .Include(d => d.NguoiDangKy)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (item == null) return NotFound();

        if (item.TrangThai != "ChoDuyet")
        {
            TempData["Error"] = "Đơn này đã được xử lý trước đó.";
            return RedirectToAction(nameof(Approve));
        }

        if (item.PhongHoc == null || item.PhongHoc.TrangThai != "HoatDong")
        {
            TempData["Error"] = "Không thể duyệt vì phòng học đang bảo trì hoặc ngừng hoạt động.";
            return RedirectToAction(nameof(Approve));
        }

        if (await IsRoomBusyAsync(item.PhongHocId, item.NgaySuDung, item.GioBatDau, item.GioKetThuc))
        {
            TempData["Error"] = "Phòng đã có lịch sử dụng trùng khung giờ này.";
            return RedirectToAction(nameof(Approve));
        }

        var adminId = GetCurrentUserId();
        item.TrangThai = "DaDuyet";
        item.NguoiDuyetId = adminId;
        item.NgayDuyet = DateTime.Now;

        var ghiChuLich = string.IsNullOrWhiteSpace(item.GhiChu)
            ? $"Đăng ký: {item.LyDo}"
            : $"{item.LyDo} ({item.GhiChu})";

        var lichPhong = new LichPhong
        {
            PhongHocId = item.PhongHocId,
            DangKyPhongId = item.Id,
            TenGiangVien = item.NguoiDangKy?.HoTen ?? "",
            NgayHoc = item.NgaySuDung.Date,
            Buoi = item.Buoi,
            GioBatDau = item.GioBatDau,
            GioKetThuc = item.GioKetThuc,
            TenLop = item.TenLop,
            MonHoc = item.MonHoc,
            GhiChu = ghiChuLich,
            NguoiTaoId = adminId,
            NgayTao = DateTime.Now
        };
        _db.LichPhongs.Add(lichPhong);

        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã duyệt đơn đăng ký phòng {item.PhongHoc.MaPhong} và tự động thêm vào Lịch phòng.";
        return RedirectToAction(nameof(Approve));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? lyDoTuChoi)
    {
        var item = await _db.DangKyPhongs.FindAsync(id);
        if (item == null) return NotFound();

        if (item.TrangThai != "ChoDuyet")
        {
            TempData["Error"] = "Đơn này đã được xử lý trước đó.";
            return RedirectToAction(nameof(Approve));
        }

        item.TrangThai = "TuChoi";
        item.LyDoTuChoi = string.IsNullOrWhiteSpace(lyDoTuChoi) ? "Không đáp ứng điều kiện sử dụng phòng" : lyDoTuChoi.Trim();
        item.NguoiDuyetId = GetCurrentUserId();
        item.NgayDuyet = DateTime.Now;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã từ chối đơn đăng ký phòng.";
        return RedirectToAction(nameof(Approve));
    }
}
