using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;
using QLPhongHoc_VietMy.Services;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize(Roles = "Admin")]
public class SchedulesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly VietMyScheduleSyncService _syncService;

    public SchedulesController(ApplicationDbContext db, VietMyScheduleSyncService syncService)
    {
        _db = db;
        _syncService = syncService;
    }

    private static string ResolveBuoi(TimeSpan start)
    {
        if (start.TotalHours < 12) return "Sáng";
        if (start.TotalHours < 17.5) return "Chiều";
        return "Tối";
    }

    private async Task LoadDropdownsAsync(int? includeRoomId = null, bool activeOnly = false)
    {
        var roomQuery = _db.PhongHocs.AsQueryable();
        if (activeOnly)
            roomQuery = roomQuery.Where(p => p.TrangThai == "HoatDong" || (includeRoomId.HasValue && p.Id == includeRoomId.Value));

        ViewBag.PhongHocs = await roomQuery
            .OrderBy(p => p.CoSo)
            .ThenBy(p => p.MaPhong)
            .ToListAsync();
        ViewBag.GiangViens = await _db.NguoiDungs
            .Where(u => u.VaiTro == "GiangVien" && u.TrangThai)
            .OrderBy(u => u.HoTen)
            .ToListAsync();
    }

    private async Task<string?> ValidateConflictAsync(LichPhong model, int? excludeId = null)
    {
        if (model.GioKetThuc <= model.GioBatDau)
            return "Giờ kết thúc phải lớn hơn giờ bắt đầu.";

        var room = await _db.PhongHocs.FindAsync(model.PhongHocId);
        if (room == null || room.TrangThai != "HoatDong")
            return "Phòng học hiện không hoạt động hoặc đang bảo trì.";

        var roomScheduleConflict = await _db.LichPhongs.FirstOrDefaultAsync(l =>
            l.PhongHocId == model.PhongHocId &&
            l.NgayHoc == model.NgayHoc.Date &&
            (!excludeId.HasValue || l.Id != excludeId.Value) &&
            l.GioBatDau < model.GioKetThuc &&
            model.GioBatDau < l.GioKetThuc);

        if (roomScheduleConflict != null)
            return $"Trùng lịch phòng {room.MaPhong} với lớp {roomScheduleConflict.TenLop} ({roomScheduleConflict.GioBatDau:hh\\:mm}-{roomScheduleConflict.GioKetThuc:hh\\:mm}).";

        var gvName = (model.TenGiangVien ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(gvName))
        {
            var lecturerConflict = await _db.LichPhongs
                .Include(l => l.PhongHoc)
                .FirstOrDefaultAsync(l =>
                    l.NgayHoc == model.NgayHoc.Date &&
                    (!excludeId.HasValue || l.Id != excludeId.Value) &&
                    l.TenGiangVien.Trim() == gvName &&
                    l.GioBatDau < model.GioKetThuc &&
                    model.GioBatDau < l.GioKetThuc);

            if (lecturerConflict != null)
                return $"Giảng viên {gvName} bị trùng lịch dạy tại phòng {lecturerConflict.PhongHoc?.MaPhong} ({lecturerConflict.GioBatDau:hh\\:mm}-{lecturerConflict.GioKetThuc:hh\\:mm}).";
        }

        return null;
    }

    public async Task<IActionResult> Index(DateTime? ngay, string? coSo, string? buoi, int? phongHocId, string? keyword)
    {
        var query = _db.LichPhongs
            .Include(l => l.PhongHoc)
            .Include(l => l.DangKyPhong)
            .AsQueryable();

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
        await LoadDropdownsAsync(activeOnly: true);
        return View(new LichPhong
        {
            NgayHoc = DateTime.Today,
            Buoi = "Sáng",
            GioBatDau = new TimeSpan(7, 30, 0),
            GioKetThuc = new TimeSpan(11, 30, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LichPhong model)
    {
        model.Buoi = ResolveBuoi(model.GioBatDau);
        var error = await ValidateConflictAsync(model);
        if (error != null)
            ModelState.AddModelError("", error);

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.PhongHocId, activeOnly: true);
            return View(model);
        }

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdStr, out var adminId))
            model.NguoiTaoId = adminId;

        model.TenGiangVien = model.TenGiangVien.Trim();
        model.TenLop = model.TenLop.Trim();
        model.MonHoc = model.MonHoc.Trim();
        model.GhiChu = model.GhiChu?.Trim();
        model.NgayHoc = model.NgayHoc.Date;
        model.NgayTao = DateTime.Now;
        _db.LichPhongs.Add(model);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã thêm lịch phòng thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _db.LichPhongs.FindAsync(id);
        if (item == null) return NotFound();

        await LoadDropdownsAsync(item.PhongHocId, activeOnly: true);
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LichPhong model)
    {
        if (id != model.Id) return BadRequest();

        model.Buoi = ResolveBuoi(model.GioBatDau);
        var error = await ValidateConflictAsync(model, id);
        if (error != null)
            ModelState.AddModelError("", error);

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.PhongHocId, activeOnly: true);
            return View(model);
        }

        var item = await _db.LichPhongs.FindAsync(id);
        if (item == null) return NotFound();

        item.PhongHocId = model.PhongHocId;
        item.TenGiangVien = (model.TenGiangVien ?? string.Empty).Trim();
        item.NgayHoc = model.NgayHoc.Date;
        item.Buoi = model.Buoi;
        item.GioBatDau = model.GioBatDau;
        item.GioKetThuc = model.GioKetThuc;
        item.TenLop = (model.TenLop ?? string.Empty).Trim();
        item.MonHoc = (model.MonHoc ?? string.Empty).Trim();
        item.GhiChu = model.GhiChu?.Trim();

        if (item.DangKyPhongId.HasValue)
        {
            var booking = await _db.DangKyPhongs.FindAsync(item.DangKyPhongId.Value);
            if (booking != null)
            {
                booking.PhongHocId = item.PhongHocId;
                booking.NgaySuDung = item.NgayHoc;
                booking.Buoi = item.Buoi;
                booking.GioBatDau = item.GioBatDau;
                booking.GioKetThuc = item.GioKetThuc;
                booking.TenLop = item.TenLop;
                booking.MonHoc = item.MonHoc;
            }
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật lịch phòng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.LichPhongs.FindAsync(id);
        if (item == null) return NotFound();

        if (item.DangKyPhongId.HasValue)
        {
            var booking = await _db.DangKyPhongs.FindAsync(item.DangKyPhongId.Value);
            if (booking != null && booking.TrangThai == "DaDuyet")
                booking.TrangThai = "DaHuy";
        }

        _db.LichPhongs.Remove(item);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa lịch phòng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncFromSchool(DateTime? ngay)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? actorId = int.TryParse(userIdStr, out var adminId) ? adminId : null;

        var result = ngay.HasValue
            ? await _syncService.SyncDateAsync(ngay.Value.Date, actorId)
            : await _syncService.SyncWindowAsync(actorId);

        if (result.DatesSynced > 0)
        {
            var extraRoom = result.NewRoomsAdded > 0 ? $", thêm mới {result.NewRoomsAdded} phòng" : "";
            var errNote = result.Errors.Count > 0 ? $" (lưu ý {result.Errors.Count} ngày lỗi mạng)" : "";
            TempData["Success"] = $"Đã đồng bộ {result.RecordsAdded} lịch học cho {result.DatesSynced} ngày từ web trường{extraRoom}{errNote}.";
        }
        else if (result.Errors.Count > 0)
        {
            TempData["Error"] = $"Không thể đồng bộ lịch trường: {string.Join("; ", result.Errors.Take(2))}";
        }
        else
        {
            TempData["Error"] = "Không có dữ liệu lịch học nào trả về từ web trường cho khoảng ngày đã chọn.";
        }

        return RedirectToAction(nameof(Index), new { ngay = ngay?.ToString("yyyy-MM-dd") });
    }
}
