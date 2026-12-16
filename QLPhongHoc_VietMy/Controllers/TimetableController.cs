using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

[Authorize]
public class TimetableController : Controller
{
    private readonly ApplicationDbContext _db;

    public TimetableController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(DateTime? ngay, string? coSo, string? buoi, string? keyword, bool xemTatCa = false)
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = int.TryParse(userIdStr, out var parsed) ? parsed : 0;
        var hoTen = User.FindFirstValue(ClaimTypes.Name) ?? "";

        var lichQuery = _db.LichHocs
            .Include(l => l.PhongHoc)
            .ThenInclude(p => p!.TrangThietBis)
            .AsQueryable();

        var bookingQuery = _db.DangKyPhongs
            .Include(d => d.PhongHoc)
            .ThenInclude(p => p!.TrangThietBis)
            .Include(d => d.GiangVien)
            .Where(d => d.TrangThai == "DaDuyet")
            .AsQueryable();

        if (role == "GiangVien" && !xemTatCa)
        {
            lichQuery = lichQuery.Where(l => l.GiangVienId == userId || l.TenGiangVien == hoTen);
            bookingQuery = bookingQuery.Where(d => d.GiangVienId == userId);
        }

        if (ngay.HasValue)
        {
            var d = ngay.Value.Date;
            lichQuery = lichQuery.Where(l => l.NgayHoc == d);
            bookingQuery = bookingQuery.Where(b => b.NgaySuDung == d);
        }

        if (!string.IsNullOrWhiteSpace(coSo))
        {
            lichQuery = lichQuery.Where(l => l.PhongHoc != null && l.PhongHoc.CoSo == coSo);
            bookingQuery = bookingQuery.Where(b => b.PhongHoc != null && b.PhongHoc.CoSo == coSo);
        }

        if (!string.IsNullOrWhiteSpace(buoi))
        {
            lichQuery = lichQuery.Where(l => l.Buoi == buoi);
            bookingQuery = bookingQuery.Where(b => b.Buoi == buoi);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            lichQuery = lichQuery.Where(l =>
                l.TenLop.Contains(k) ||
                l.MonHoc.Contains(k) ||
                l.TenGiangVien.Contains(k) ||
                (l.PhongHoc != null && l.PhongHoc.MaPhong.Contains(k)));

            bookingQuery = bookingQuery.Where(b =>
                b.TenLop.Contains(k) ||
                b.MonHoc.Contains(k) ||
                (b.GiangVien != null && b.GiangVien.HoTen.Contains(k)) ||
                (b.PhongHoc != null && b.PhongHoc.MaPhong.Contains(k)));
        }

        var lichList = await lichQuery.ToListAsync();
        var bookingList = await bookingQuery.ToListAsync();

        var items = lichList.Select(l => new TimetableItemViewModel
        {
            Ngay = l.NgayHoc,
            Buoi = l.Buoi,
            GioBatDau = l.GioBatDau,
            GioKetThuc = l.GioKetThuc,
            PhongHocId = l.PhongHocId,
            MaPhong = l.PhongHoc?.MaPhong ?? "",
            TenPhong = l.PhongHoc?.TenPhong ?? "",
            CoSo = l.PhongHoc?.CoSo ?? "",
            SucChua = l.PhongHoc?.SucChua ?? 0,
            MoTaPhong = l.PhongHoc?.MoTa,
            ThietBis = l.PhongHoc?.TrangThietBis.ToList() ?? new(),
            TenLop = l.TenLop,
            MonHoc = l.MonHoc,
            TenGiangVien = l.TenGiangVien,
            GhiChu = l.GhiChu,
            Nguon = "LichHoc"
        }).Concat(bookingList.Select(b => new TimetableItemViewModel
        {
            Ngay = b.NgaySuDung,
            Buoi = b.Buoi,
            GioBatDau = b.GioBatDau,
            GioKetThuc = b.GioKetThuc,
            PhongHocId = b.PhongHocId,
            MaPhong = b.PhongHoc?.MaPhong ?? "",
            TenPhong = b.PhongHoc?.TenPhong ?? "",
            CoSo = b.PhongHoc?.CoSo ?? "",
            SucChua = b.PhongHoc?.SucChua ?? 0,
            MoTaPhong = b.PhongHoc?.MoTa,
            ThietBis = b.PhongHoc?.TrangThietBis.ToList() ?? new(),
            TenLop = b.TenLop,
            MonHoc = b.MonHoc,
            TenGiangVien = b.GiangVien?.HoTen ?? "",
            GhiChu = string.IsNullOrWhiteSpace(b.GhiChu) ? $"Đăng ký: {b.LyDo}" : $"{b.LyDo} ({b.GhiChu})",
            Nguon = "DangKy"
        }))
        .OrderByDescending(x => x.Ngay)
        .ThenBy(x => x.GioBatDau)
        .ToList();

        ViewBag.Role = role;
        ViewBag.Ngay = ngay?.ToString("yyyy-MM-dd");
        ViewBag.CoSo = coSo;
        ViewBag.Buoi = buoi;
        ViewBag.Keyword = keyword;
        ViewBag.XemTatCa = xemTatCa;

        return View(items);
    }

    public async Task<IActionResult> AvailableRooms(DateTime? ngay, string? buoi, string? gioBatDau, string? gioKetThuc, string? coSo, string? loaiPhong, int? sucChuaMin)
    {
        var targetDate = (ngay ?? DateTime.Today).Date;
        var selectedBuoi = string.IsNullOrWhiteSpace(buoi) ? "Sáng" : buoi;
        var start = TimeSpan.TryParse(gioBatDau, out var s) ? s : selectedBuoi switch
        {
            "Chiều" => new TimeSpan(13, 0, 0),
            "Tối" => new TimeSpan(18, 30, 0),
            _ => new TimeSpan(7, 30, 0)
        };
        var end = TimeSpan.TryParse(gioKetThuc, out var e) ? e : selectedBuoi switch
        {
            "Chiều" => new TimeSpan(17, 0, 0),
            "Tối" => new TimeSpan(21, 30, 0),
            _ => new TimeSpan(11, 30, 0)
        };

        var busyRoomIdsFromSchedule = await _db.LichHocs
            .Where(l => l.NgayHoc == targetDate && l.GioBatDau < end && start < l.GioKetThuc)
            .Select(l => l.PhongHocId)
            .ToListAsync();

        var busyRoomIdsFromBookings = await _db.DangKyPhongs
            .Where(d => d.NgaySuDung == targetDate && d.TrangThai == "DaDuyet" && d.GioBatDau < end && start < d.GioKetThuc)
            .Select(d => d.PhongHocId)
            .ToListAsync();

        var busyIds = busyRoomIdsFromSchedule.Concat(busyRoomIdsFromBookings).ToHashSet();

        var query = _db.PhongHocs
            .Include(p => p.TrangThietBis)
            .Where(p => p.TrangThai == "HoatDong" && !busyIds.Contains(p.Id));

        if (!string.IsNullOrWhiteSpace(coSo))
            query = query.Where(p => p.CoSo == coSo);

        if (!string.IsNullOrWhiteSpace(loaiPhong))
            query = query.Where(p => p.LoaiPhong == loaiPhong);

        if (sucChuaMin.HasValue && sucChuaMin.Value > 0)
            query = query.Where(p => p.SucChua >= sucChuaMin.Value);

        var available = await query.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();

        ViewBag.Ngay = targetDate.ToString("yyyy-MM-dd");
        ViewBag.Buoi = selectedBuoi;
        ViewBag.GioBatDau = start.ToString(@"hh\:mm");
        ViewBag.GioKetThuc = end.ToString(@"hh\:mm");
        ViewBag.CoSo = coSo;
        ViewBag.LoaiPhong = loaiPhong;
        ViewBag.SucChuaMin = sucChuaMin;

        return View(available);
    }
}

