using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;
using QLPhongHoc_VietMy.Services;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize(Roles = "Admin")]
public class RoomsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly VietMyScheduleSyncService _syncService;

    public RoomsController(ApplicationDbContext db, VietMyScheduleSyncService syncService)
    {
        _db = db;
        _syncService = syncService;
    }

    public async Task<IActionResult> Index(string? keyword, string? coSo, string? trangThai)
    {
        var query = _db.PhongHocs.Include(p => p.TrangThietBis).AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(p => p.MaPhong.Contains(k) || p.TenPhong.Contains(k));
        }

        if (!string.IsNullOrWhiteSpace(coSo))
            query = query.Where(p => p.CoSo == coSo);

        if (!string.IsNullOrWhiteSpace(trangThai))
            query = query.Where(p => p.TrangThai == trangThai);

        ViewBag.Keyword = keyword;
        ViewBag.CoSo = coSo;
        ViewBag.TrangThai = trangThai;

        var rooms = await query.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();
        return View(rooms);
    }

    private static readonly HashSet<string> ValidCampuses = new() { "Phúc diễn", "Dinhle", "Cầu Giấy", "Online" };
    private static readonly HashSet<string> ValidRoomStatuses = new() { "HoatDong", "BaoTri", "NgungHoatDong" };

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PhongHoc { TrangThai = "HoatDong", SucChua = 40, CoSo = "Dinhle", LoaiPhong = "Lý thuyết" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PhongHoc model)
    {
        model.MaPhong = model.MaPhong?.Trim() ?? string.Empty;
        model.TenPhong = model.TenPhong?.Trim() ?? string.Empty;
        model.LoaiPhong = model.LoaiPhong?.Trim() ?? string.Empty;
        model.MoTa = model.MoTa?.Trim();

        ModelState.Clear();
        TryValidateModel(model);

        if (!ValidCampuses.Contains(model.CoSo))
            ModelState.AddModelError(nameof(PhongHoc.CoSo), "Cơ sở không hợp lệ.");

        if (!ValidRoomStatuses.Contains(model.TrangThai))
            ModelState.AddModelError(nameof(PhongHoc.TrangThai), "Trạng thái phòng không hợp lệ.");

        if (await _db.PhongHocs.AnyAsync(p => p.MaPhong == model.MaPhong))
            ModelState.AddModelError(nameof(PhongHoc.MaPhong), "Mã phòng đã tồn tại.");

        if (!ModelState.IsValid)
            return View(model);

        _db.PhongHocs.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã thêm phòng học {model.MaPhong}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var room = await _db.PhongHocs.FindAsync(id);
        if (room == null) return NotFound();
        return View(room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PhongHoc model)
    {
        if (id != model.Id) return BadRequest();

        model.MaPhong = model.MaPhong?.Trim() ?? string.Empty;
        model.TenPhong = model.TenPhong?.Trim() ?? string.Empty;
        model.LoaiPhong = model.LoaiPhong?.Trim() ?? string.Empty;
        model.MoTa = model.MoTa?.Trim();

        ModelState.Clear();
        TryValidateModel(model);

        if (!ValidCampuses.Contains(model.CoSo))
            ModelState.AddModelError(nameof(PhongHoc.CoSo), "Cơ sở không hợp lệ.");

        if (!ValidRoomStatuses.Contains(model.TrangThai))
            ModelState.AddModelError(nameof(PhongHoc.TrangThai), "Trạng thái phòng không hợp lệ.");

        if (await _db.PhongHocs.AnyAsync(p => p.Id != id && p.MaPhong == model.MaPhong))
            ModelState.AddModelError(nameof(PhongHoc.MaPhong), "Mã phòng đã được phòng khác sử dụng.");

        if (!ModelState.IsValid)
            return View(model);

        var room = await _db.PhongHocs.FindAsync(id);
        if (room == null) return NotFound();

        room.MaPhong = model.MaPhong;
        room.TenPhong = model.TenPhong;
        room.CoSo = model.CoSo;
        room.LoaiPhong = model.LoaiPhong;
        room.SucChua = model.SucChua;
        room.TrangThai = model.TrangThai;
        room.MoTa = model.MoTa;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật phòng học {room.MaPhong}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var room = await _db.PhongHocs.FindAsync(id);
        if (room == null) return NotFound();

        room.TrangThai = room.TrangThai == "HoatDong" ? "BaoTri" : "HoatDong";
        await _db.SaveChangesAsync();

        TempData["Success"] = room.TrangThai == "HoatDong"
            ? $"Đã mở lại phòng {room.MaPhong}."
            : $"Đã chuyển phòng {room.MaPhong} sang trạng thái Bảo trì.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncFromSchool()
    {
        var result = await _syncService.SyncRoomsOnlyAsync();

        if (result.NewRoomsAdded > 0)
        {
            var preview = string.Join(", ", result.AddedRoomCodes.Take(10));
            if (result.AddedRoomCodes.Count > 10)
                preview += ", ...";
            var skipNote = result.RoomsSkipped > 0 ? $" (đã bỏ qua {result.RoomsSkipped} phòng đã tồn tại)." : ".";
            var errNote = result.Errors.Count > 0 ? $" Lưu ý {result.Errors.Count} ngày lỗi mạng." : "";
            TempData["Success"] = $"Đã thêm mới {result.NewRoomsAdded} phòng từ web trường: {preview}{skipNote}{errNote}";
        }
        else if (result.Errors.Count > 0 && result.DatesSynced == 0)
        {
            TempData["Error"] = $"Không thể đồng bộ phòng học từ web trường: {string.Join("; ", result.Errors.Take(2))}";
        }
        else
        {
            var errNote = result.Errors.Count > 0 ? $" (lưu ý {result.Errors.Count} ngày lỗi mạng)" : "";
            TempData["Success"] = $"Không có phòng mới — {result.RoomsSkipped} phòng trên web trường đều đã có sẵn trong hệ thống{errNote}.";
        }

        return RedirectToAction(nameof(Index));
    }
}
