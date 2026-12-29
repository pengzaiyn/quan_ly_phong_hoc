using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize(Roles = "Admin")]
public class EquipmentsController : Controller
{
    private readonly ApplicationDbContext _db;

    public EquipmentsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int? phongHocId, string? tinhTrang)
    {
        var query = _db.TrangThietBis.Include(t => t.PhongHoc).AsQueryable();

        if (phongHocId.HasValue)
            query = query.Where(t => t.PhongHocId == phongHocId.Value);

        if (!string.IsNullOrWhiteSpace(tinhTrang))
            query = query.Where(t => t.TinhTrang == tinhTrang);

        ViewBag.PhongHocs = await _db.PhongHocs.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();
        ViewBag.PhongHocId = phongHocId;
        ViewBag.TinhTrang = tinhTrang;

        var items = await query.OrderBy(t => t.PhongHoc!.MaPhong).ThenBy(t => t.TenThietBi).ToListAsync();
        return View(items);
    }

    private static readonly HashSet<string> ValidStatuses = new() { "Tot", "DangSuaChua", "Hong" };

    [HttpGet]
    public async Task<IActionResult> Create(int? phongHocId)
    {
        ViewBag.PhongHocs = await _db.PhongHocs.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();
        return View(new TrangThietBi { PhongHocId = phongHocId ?? 0, SoLuong = 1, TinhTrang = "Tot" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TrangThietBi model)
    {
        model.TenThietBi = model.TenThietBi?.Trim() ?? string.Empty;
        model.GhiChu = model.GhiChu?.Trim();

        ModelState.Clear();
        TryValidateModel(model);

        if (model.PhongHocId <= 0 || !await _db.PhongHocs.AnyAsync(p => p.Id == model.PhongHocId))
            ModelState.AddModelError(nameof(TrangThietBi.PhongHocId), "Vui lòng chọn phòng học hợp lệ.");

        if (!ValidStatuses.Contains(model.TinhTrang))
            ModelState.AddModelError(nameof(TrangThietBi.TinhTrang), "Tình trạng thiết bị không hợp lệ.");

        if (!ModelState.IsValid)
        {
            ViewBag.PhongHocs = await _db.PhongHocs.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();
            return View(model);
        }

        model.NgayCapNhat = DateTime.Now;
        _db.TrangThietBis.Add(model);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã thêm thiết bị {model.TenThietBi}.";
        return RedirectToAction(nameof(Index), new { phongHocId = model.PhongHocId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _db.TrangThietBis.FindAsync(id);
        if (item == null) return NotFound();

        ViewBag.PhongHocs = await _db.PhongHocs.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TrangThietBi model)
    {
        if (id != model.Id) return BadRequest();

        model.TenThietBi = model.TenThietBi?.Trim() ?? string.Empty;
        model.GhiChu = model.GhiChu?.Trim();

        ModelState.Clear();
        TryValidateModel(model);

        if (model.PhongHocId <= 0 || !await _db.PhongHocs.AnyAsync(p => p.Id == model.PhongHocId))
            ModelState.AddModelError(nameof(TrangThietBi.PhongHocId), "Vui lòng chọn phòng học hợp lệ.");

        if (!ValidStatuses.Contains(model.TinhTrang))
            ModelState.AddModelError(nameof(TrangThietBi.TinhTrang), "Tình trạng thiết bị không hợp lệ.");

        if (!ModelState.IsValid)
        {
            ViewBag.PhongHocs = await _db.PhongHocs.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();
            return View(model);
        }

        var item = await _db.TrangThietBis.FindAsync(id);
        if (item == null) return NotFound();

        item.PhongHocId = model.PhongHocId;
        item.TenThietBi = model.TenThietBi;
        item.SoLuong = model.SoLuong;
        item.TinhTrang = model.TinhTrang;
        item.GhiChu = model.GhiChu;
        item.NgayCapNhat = DateTime.Now;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật thiết bị {item.TenThietBi}.";
        return RedirectToAction(nameof(Index), new { phongHocId = item.PhongHocId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.TrangThietBis.FindAsync(id);
        if (item == null) return NotFound();

        var phongId = item.PhongHocId;
        _db.TrangThietBis.Remove(item);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã xóa thiết bị.";
        return RedirectToAction(nameof(Index), new { phongHocId = phongId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRepairing(int id, string? ghiChu, string? returnUrl)
    {
        var item = await _db.TrangThietBis
            .Include(t => t.PhongHoc)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (item == null) return NotFound();

        var cleanNote = ghiChu?.Trim();
        if (!string.IsNullOrEmpty(cleanNote))
        {
            item.GhiChu = cleanNote.Length > 255 ? cleanNote[..255] : cleanNote;
        }

        item.TinhTrang = "DangSuaChua";
        item.NgayCapNhat = DateTime.Now;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã ghi nhận gọi thợ cho thiết bị {item.TenThietBi} ({item.PhongHoc?.MaPhong}) và cập nhật sang trạng thái Đang sửa chữa.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index), new { phongHocId = item.PhongHocId });
    }
}
