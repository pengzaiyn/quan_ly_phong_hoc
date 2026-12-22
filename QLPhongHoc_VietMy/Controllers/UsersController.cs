using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _db;

    public UsersController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? keyword, string? vaiTro, bool? trangThai)
    {
        var query = _db.NguoiDungs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(u => u.HoTen.Contains(k) || u.Email.Contains(k) || u.MaSo.Contains(k));
        }

        if (!string.IsNullOrWhiteSpace(vaiTro))
            query = query.Where(u => u.VaiTro == vaiTro);

        if (trangThai.HasValue)
            query = query.Where(u => u.TrangThai == trangThai.Value);

        ViewBag.Keyword = keyword;
        ViewBag.VaiTro = vaiTro;
        ViewBag.TrangThai = trangThai;

        var users = await query.OrderBy(u => u.VaiTro).ThenBy(u => u.MaSo).ToListAsync();
        return View(users);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new NguoiDung { TrangThai = true, VaiTro = "GiangVien" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NguoiDung model, string plainPassword)
    {
        ModelState.Remove(nameof(NguoiDung.MatKhauHash));

        if (string.IsNullOrWhiteSpace(plainPassword) || plainPassword.Length < 6)
            ModelState.AddModelError("", "Mật khẩu phải có ít nhất 6 ký tự.");

        if (model.VaiTro != "Admin" && model.VaiTro != "GiangVien")
            ModelState.AddModelError(nameof(NguoiDung.VaiTro), "Chỉ hỗ trợ vai trò Admin hoặc Giảng viên.");

        if (await _db.NguoiDungs.AnyAsync(u => u.Email == model.Email || u.MaSo == model.MaSo))
            ModelState.AddModelError("", "Mã số hoặc Email đã tồn tại trong hệ thống.");

        if (!ModelState.IsValid)
            return View(model);

        model.MatKhauHash = DbSeeder.HashPassword(model, plainPassword);
        model.NgayTao = DateTime.Now;
        _db.NguoiDungs.Add(model);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã tạo tài khoản cho {model.HoTen}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _db.NguoiDungs.FindAsync(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, NguoiDung model, string? newPassword)
    {
        if (id != model.Id) return BadRequest();
        ModelState.Remove(nameof(NguoiDung.MatKhauHash));

        var user = await _db.NguoiDungs.FindAsync(id);
        if (user == null) return NotFound();

        if (model.VaiTro != "Admin" && model.VaiTro != "GiangVien")
            ModelState.AddModelError(nameof(NguoiDung.VaiTro), "Chỉ hỗ trợ vai trò Admin hoặc Giảng viên.");

        if (await _db.NguoiDungs.AnyAsync(u => u.Id != id && (u.Email == model.Email || u.MaSo == model.MaSo)))
            ModelState.AddModelError("", "Mã số hoặc Email đã được tài khoản khác sử dụng.");

        if (!ModelState.IsValid)
            return View(model);

        user.MaSo = model.MaSo;
        user.HoTen = model.HoTen;
        user.Email = model.Email;
        user.VaiTro = model.VaiTro;
        user.TrangThai = model.TrangThai;

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            if (newPassword.Length < 6)
            {
                ModelState.AddModelError("", "Mật khẩu mới phải có ít nhất 6 ký tự.");
                return View(model);
            }
            user.MatKhauHash = DbSeeder.HashPassword(user, newPassword);
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật thông tin tài khoản {user.HoTen}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var user = await _db.NguoiDungs.FindAsync(id);
        if (user == null) return NotFound();

        user.TrangThai = !user.TrangThai;
        await _db.SaveChangesAsync();

        TempData["Success"] = user.TrangThai
            ? $"Đã mở khóa tài khoản {user.HoTen}."
            : $"Đã khóa tài khoản {user.HoTen}.";
        return RedirectToAction(nameof(Index));
    }
}

