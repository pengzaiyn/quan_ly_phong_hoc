using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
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

    private int GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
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
        model.MaSo = model.MaSo?.Trim() ?? string.Empty;
        model.HoTen = model.HoTen?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;

        ModelState.Clear();
        TryValidateModel(model);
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

        model.MaSo = model.MaSo?.Trim() ?? string.Empty;
        model.HoTen = model.HoTen?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;

        ModelState.Clear();
        TryValidateModel(model);
        ModelState.Remove(nameof(NguoiDung.MatKhauHash));

        var user = await _db.NguoiDungs.FindAsync(id);
        if (user == null) return NotFound();

        var currentUserId = GetCurrentUserId();
        if (id == currentUserId)
        {
            if (!model.TrangThai)
                ModelState.AddModelError(nameof(NguoiDung.TrangThai), "Bạn không thể tự khóa tài khoản đang đăng nhập của chính mình.");
            if (model.VaiTro != "Admin")
                ModelState.AddModelError(nameof(NguoiDung.VaiTro), "Bạn không thể tự hạ quyền quản trị của chính mình.");
        }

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

        if (user.Id == GetCurrentUserId())
        {
            TempData["Error"] = "Bạn không thể tự khóa tài khoản đang đăng nhập của chính mình.";
            return RedirectToAction(nameof(Index));
        }

        user.TrangThai = !user.TrangThai;
        await _db.SaveChangesAsync();

        TempData["Success"] = user.TrangThai
            ? $"Đã mở khóa tài khoản {user.HoTen}."
            : $"Đã khóa tài khoản {user.HoTen}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult DownloadImportTemplate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("STT,Họ và tên,Giới tính,Ngày sinh,Email");
        sb.AppendLine("1,Phạm Xuân Mạnh,Nam,01/01/1990,manhpx@caodangvietmy.edu.vn");

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var bytes = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, bytes, preamble.Length, body.Length);
        return File(bytes, "text/csv; charset=utf-8", "mau-import-giang-vien.csv");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportCsv(IFormFile? csvFile, string? defaultPassword)
    {
        if (csvFile == null || csvFile.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn file CSV theo mẫu để nhập danh sách giảng viên.";
            return RedirectToAction(nameof(Index));
        }

        var password = string.IsNullOrWhiteSpace(defaultPassword) ? "123456" : defaultPassword.Trim();
        if (password.Length < 6)
        {
            TempData["Error"] = "Mật khẩu mặc định phải có ít nhất 6 ký tự.";
            return RedirectToAction(nameof(Index));
        }

        var existingEmails = (await _db.NguoiDungs.Select(u => u.Email.ToLower()).ToListAsync()).ToHashSet();
        var existingCodes = await _db.NguoiDungs.Where(u => u.MaSo.StartsWith("GV")).Select(u => u.MaSo).ToListAsync();
        var nextNum = 1;
        foreach (var code in existingCodes)
        {
            var m = Regex.Match(code, @"^GV(\d+)$", RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n >= nextNum)
                nextNum = n + 1;
        }

        var added = 0;
        var skipped = 0;
        using var reader = new StreamReader(csvFile.OpenReadStream(), Encoding.UTF8, true);
        var lineIndex = 0;
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line)) continue;
            lineIndex++;
            if (lineIndex == 1 && (line.Contains("Họ và tên", StringComparison.OrdinalIgnoreCase) || line.Contains("Email", StringComparison.OrdinalIgnoreCase)))
                continue;

            var cols = ParseCsvLine(line);
            if (cols.Count < 5)
            {
                skipped++;
                continue;
            }

            var hoTen = cols[1].Trim();
            var email = cols[4].Trim();
            if (string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            {
                skipped++;
                continue;
            }

            if (!existingEmails.Add(email.ToLowerInvariant()))
            {
                skipped++;
                continue;
            }

            var user = new NguoiDung
            {
                MaSo = $"GV{nextNum:D3}",
                HoTen = hoTen.Length > 120 ? hoTen[..120] : hoTen,
                Email = email.Length > 150 ? email[..150] : email,
                VaiTro = "GiangVien",
                TrangThai = true,
                NgayTao = DateTime.Now
            };
            user.MatKhauHash = DbSeeder.HashPassword(user, password);
            _db.NguoiDungs.Add(user);
            nextNum++;
            added++;
        }

        if (added > 0)
            await _db.SaveChangesAsync();

        if (added > 0)
            TempData["Success"] = $"Đã import {added} giảng viên mới (bỏ qua {skipped} dòng trùng hoặc không hợp lệ). Mật khẩu mặc định: {password}.";
        else
            TempData["Error"] = $"Không có giảng viên mới nào được thêm (đã bỏ qua {skipped} dòng trùng hoặc không hợp lệ).";

        return RedirectToAction(nameof(Index));
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString());
        return result;
    }
}

