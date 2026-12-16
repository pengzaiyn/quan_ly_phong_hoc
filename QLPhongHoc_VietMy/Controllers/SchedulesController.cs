using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize(Roles = "Admin")]
public class SchedulesController : Controller
{
    private readonly ApplicationDbContext _db;

    public SchedulesController(ApplicationDbContext db)
    {
        _db = db;
    }

    private async Task LoadDropdownsAsync()
    {
        ViewBag.PhongHocs = await _db.PhongHocs
            .OrderBy(p => p.CoSo)
            .ThenBy(p => p.MaPhong)
            .ToListAsync();
        ViewBag.GiangViens = await _db.NguoiDungs
            .Where(u => u.VaiTro == "GiangVien" && u.TrangThai)
            .OrderBy(u => u.HoTen)
            .ToListAsync();
    }

    private async Task<string?> ValidateConflictAsync(LichHoc model, int? excludeId = null)
    {
        if (model.GioKetThuc <= model.GioBatDau)
            return "Giờ kết thúc phải lớn hơn giờ bắt đầu.";

        var room = await _db.PhongHocs.FindAsync(model.PhongHocId);
        if (room == null || room.TrangThai != "HoatDong")
            return "Phòng học hiện không hoạt động hoặc đang bảo trì.";

        var roomScheduleConflict = await _db.LichHocs.FirstOrDefaultAsync(l =>
            l.PhongHocId == model.PhongHocId &&
            l.NgayHoc == model.NgayHoc.Date &&
            (!excludeId.HasValue || l.Id != excludeId.Value) &&
            l.GioBatDau < model.GioKetThuc &&
            model.GioBatDau < l.GioKetThuc);

        if (roomScheduleConflict != null)
            return $"Trùng lịch phòng {room.MaPhong} với lớp {roomScheduleConflict.TenLop} ({roomScheduleConflict.GioBatDau:hh\\:mm}-{roomScheduleConflict.GioKetThuc:hh\\:mm}).";

        var roomBookingConflict = await _db.DangKyPhongs.FirstOrDefaultAsync(d =>
            d.PhongHocId == model.PhongHocId &&
            d.NgaySuDung == model.NgayHoc.Date &&
            d.TrangThai == "DaDuyet" &&
            d.GioBatDau < model.GioKetThuc &&
            model.GioBatDau < d.GioKetThuc);

        if (roomBookingConflict != null)
            return $"Trùng đơn đăng ký đã duyệt tại phòng {room.MaPhong} ({roomBookingConflict.GioBatDau:hh\\:mm}-{roomBookingConflict.GioKetThuc:hh\\:mm}).";

        var gvName = model.TenGiangVien.Trim();
        var lecturerConflict = await _db.LichHocs
            .Include(l => l.PhongHoc)
            .FirstOrDefaultAsync(l =>
                l.NgayHoc == model.NgayHoc.Date &&
                (!excludeId.HasValue || l.Id != excludeId.Value) &&
                ((model.GiangVienId.HasValue && l.GiangVienId == model.GiangVienId) || l.TenGiangVien == gvName) &&
                l.GioBatDau < model.GioKetThuc &&
                model.GioBatDau < l.GioKetThuc);

        if (lecturerConflict != null)
            return $"Giảng viên {gvName} bị trùng lịch dạy tại phòng {lecturerConflict.PhongHoc?.MaPhong} ({lecturerConflict.GioBatDau:hh\\:mm}-{lecturerConflict.GioKetThuc:hh\\:mm}).";

        return null;
    }

    public async Task<IActionResult> Index(DateTime? ngay, string? coSo, string? buoi, int? phongHocId, string? keyword)
    {
        var query = _db.LichHocs.Include(l => l.PhongHoc).AsQueryable();

        if (ngay.HasValue)
            query = query.Where(l => l.NgayHoc == ngay.Value.Date);

        if (!string.IsNullOrWhiteSpace(coSo))
            query = query.Where(l => l.PhongHoc != null && l.PhongHoc.CoSo == coSo);

        if (!string.IsNullOrWhiteSpace(buoi))
            query = query.Where(l => l.Buoi == buoi);

        if (phongHocId.HasValue)
            query = query.Where(l => l.PhongHocId == phongHocId.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(l => l.TenLop.Contains(k) || l.MonHoc.Contains(k) || l.TenGiangVien.Contains(k));
        }

        await LoadDropdownsAsync();
        ViewBag.Ngay = ngay?.ToString("yyyy-MM-dd");
        ViewBag.CoSo = coSo;
        ViewBag.Buoi = buoi;
        ViewBag.PhongHocId = phongHocId;
        ViewBag.Keyword = keyword;

        var list = await query
            .OrderByDescending(l => l.NgayHoc)
            .ThenBy(l => l.GioBatDau)
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        return View(new LichHoc
        {
            NgayHoc = DateTime.Today,
            Buoi = "Sáng",
            GioBatDau = new TimeSpan(7, 30, 0),
            GioKetThuc = new TimeSpan(11, 30, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LichHoc model)
    {
        if (model.GiangVienId.HasValue && string.IsNullOrWhiteSpace(model.TenGiangVien))
        {
            var gv = await _db.NguoiDungs.FindAsync(model.GiangVienId.Value);
            if (gv != null) model.TenGiangVien = gv.HoTen;
        }

        var error = await ValidateConflictAsync(model);
        if (error != null)
            ModelState.AddModelError("", error);

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync();
            return View(model);
        }

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdStr, out var adminId))
            model.NguoiTaoId = adminId;

        model.NgayHoc = model.NgayHoc.Date;
        model.NgayTao = DateTime.Now;
        _db.LichHocs.Add(model);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã thêm lịch học thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _db.LichHocs.FindAsync(id);
        if (item == null) return NotFound();

        await LoadDropdownsAsync();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LichHoc model)
    {
        if (id != model.Id) return BadRequest();

        if (model.GiangVienId.HasValue && string.IsNullOrWhiteSpace(model.TenGiangVien))
        {
            var gv = await _db.NguoiDungs.FindAsync(model.GiangVienId.Value);
            if (gv != null) model.TenGiangVien = gv.HoTen;
        }

        var error = await ValidateConflictAsync(model, id);
        if (error != null)
            ModelState.AddModelError("", error);

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync();
            return View(model);
        }

        var item = await _db.LichHocs.FindAsync(id);
        if (item == null) return NotFound();

        item.PhongHocId = model.PhongHocId;
        item.GiangVienId = model.GiangVienId;
        item.TenGiangVien = model.TenGiangVien.Trim();
        item.NgayHoc = model.NgayHoc.Date;
        item.Buoi = model.Buoi;
        item.GioBatDau = model.GioBatDau;
        item.GioKetThuc = model.GioKetThuc;
        item.TenLop = model.TenLop.Trim();
        item.MonHoc = model.MonHoc.Trim();
        item.GhiChu = model.GhiChu;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật lịch học.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.LichHocs.FindAsync(id);
        if (item == null) return NotFound();

        _db.LichHocs.Remove(item);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa lịch học.";
        return RedirectToAction(nameof(Index));
    }
}

