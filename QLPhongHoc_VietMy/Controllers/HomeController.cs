using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;

namespace QLPhongHoc_VietMy.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Index", "Timetable");

        try
        {
            ViewBag.TongPhong = await _db.PhongHocs.CountAsync();
            ViewBag.PhongHoatDong = await _db.PhongHocs.CountAsync(p => p.TrangThai == "HoatDong");
            ViewBag.DonChoDuyet = await _db.DangKyPhongs.CountAsync(d => d.TrangThai == "ChoDuyet");
            ViewBag.TongLichHomNay = await _db.LichPhongs.CountAsync();
        }
        catch
        {
            ViewBag.TongPhong = 0;
            ViewBag.PhongHoatDong = 0;
            ViewBag.DonChoDuyet = 0;
            ViewBag.TongLichHomNay = 0;
        }
        return View();
    }
}
