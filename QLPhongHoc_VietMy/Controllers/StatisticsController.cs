using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize(Roles = "Admin")]
public class StatisticsController : Controller
{
    private readonly ApplicationDbContext _db;

    public StatisticsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string ky = "thang", DateTime? moc = null)
    {
        var anchor = (moc ?? DateTime.Today).Date;
        DateTime tuNgay;
        DateTime denNgay;

        if (ky == "tuan")
        {
            var diff = (7 + (anchor.DayOfWeek - DayOfWeek.Monday)) % 7;
            tuNgay = anchor.AddDays(-diff);
            denNgay = tuNgay.AddDays(6);
        }
        else if (ky == "nam")
        {
            tuNgay = new DateTime(anchor.Year, 1, 1);
            denNgay = new DateTime(anchor.Year, 12, 31);
        }
        else
        {
            ky = "thang";
            tuNgay = new DateTime(anchor.Year, anchor.Month, 1);
            denNgay = tuNgay.AddMonths(1).AddDays(-1);
        }

        var phongs = await _db.PhongHocs.OrderBy(p => p.MaPhong).ToListAsync();

        var lichInRange = await _db.LichPhongs
            .Where(l => l.NgayHoc >= tuNgay && l.NgayHoc <= denNgay)
            .Select(l => new { l.PhongHocId, l.DangKyPhongId })
            .ToListAsync();

        var fixedCounts = lichInRange
            .Where(x => x.DangKyPhongId == null)
            .GroupBy(x => x.PhongHocId)
            .ToDictionary(g => g.Key, g => g.Count());

        var bookingCounts = lichInRange
            .Where(x => x.DangKyPhongId != null)
            .GroupBy(x => x.PhongHocId)
            .ToDictionary(g => g.Key, g => g.Count());

        var roomStats = phongs.Select(p => new RoomUsageStatItem
        {
            MaPhong = p.MaPhong,
            TenPhong = p.TenPhong,
            CoSo = p.CoSo,
            SoLuotLichHoc = fixedCounts.GetValueOrDefault(p.Id, 0),
            SoLuotDangKy = bookingCounts.GetValueOrDefault(p.Id, 0)
        })
        .OrderByDescending(x => x.TongLuot)
        .ThenBy(x => x.MaPhong)
        .ToList();

        var thietBis = await _db.TrangThietBis.Include(t => t.PhongHoc).ToListAsync();
        var topRoom = roomStats.FirstOrDefault(x => x.TongLuot > 0);

        var vm = new StatisticsViewModel
        {
            Ky = ky,
            Moc = anchor,
            TuNgay = tuNgay,
            DenNgay = denNgay,
            TongSoPhong = phongs.Count,
            TongLuotSuDung = roomStats.Sum(x => x.TongLuot),
            PhongDungNhieuNhat = topRoom != null ? $"{topRoom.MaPhong} ({topRoom.TongLuot} lượt)" : "Chưa có dữ liệu",
            ThietBiTot = thietBis.Where(t => t.TinhTrang == "Tot").Sum(t => t.SoLuong),
            ThietBiDangSua = thietBis.Where(t => t.TinhTrang == "DangSuaChua").Sum(t => t.SoLuong),
            ThietBiHong = thietBis.Where(t => t.TinhTrang == "Hong").Sum(t => t.SoLuong),
            SoThietBiSuCo = thietBis.Count(t => t.TinhTrang != "Tot"),
            LuotTheoPhong = roomStats,
            DanhSachThietBiSuCo = thietBis.Where(t => t.TinhTrang != "Tot").OrderBy(t => t.PhongHoc!.MaPhong).ToList()
        };

        return View(vm);
    }
}
