using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;

namespace QLPhongHoc_VietMy.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _db;

    public AccountController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ tên đăng nhập/email và mật khẩu.";
            return View();
        }

        var key = username.Trim();
        var user = await _db.NguoiDungs
            .FirstOrDefaultAsync(u => u.Email == key || u.MaSo == key);

        if (user == null || !DbSeeder.VerifyPassword(user, password))
        {
            ViewBag.Error = "Thông tin đăng nhập không chính xác.";
            return View();
        }

        if (!user.TrangThai)
        {
            ViewBag.Error = "Tài khoản của bạn đang bị khóa. Vui lòng liên hệ Quản trị viên.";
            return View();
        }

        if (user.VaiTro != "Admin" && user.VaiTro != "GiangVien")
        {
            ViewBag.Error = "Chỉ tài khoản Giảng viên và Quản trị viên mới cần đăng nhập. Sinh viên vui lòng xem TKB và đăng ký phòng trực tiếp không cần tài khoản.";
            return View();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.VaiTro),
            new("MaSo", user.MaSo)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Timetable");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return RedirectToAction(nameof(Login));

        var user = await _db.NguoiDungs.FindAsync(userId);
        if (user == null)
            return RedirectToAction(nameof(Login));

        return View(user);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return RedirectToAction(nameof(Login));

        var user = await _db.NguoiDungs.FindAsync(userId);
        if (user == null)
            return RedirectToAction(nameof(Login));

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
            return RedirectToAction(nameof(Profile));
        }

        if (newPassword != confirmPassword)
        {
            TempData["Error"] = "Xác nhận mật khẩu mới không khớp.";
            return RedirectToAction(nameof(Profile));
        }

        if (!DbSeeder.VerifyPassword(user, currentPassword))
        {
            TempData["Error"] = "Mật khẩu hiện tại không đúng.";
            return RedirectToAction(nameof(Profile));
        }

        user.MatKhauHash = DbSeeder.HashPassword(user, newPassword);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đổi mật khẩu thành công.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}

