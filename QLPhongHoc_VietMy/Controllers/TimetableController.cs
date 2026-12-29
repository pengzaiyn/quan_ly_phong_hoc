using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

[AllowAnonymous]
public class TimetableController : Controller
{
    private readonly ApplicationDbContext _db;

    public TimetableController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(DateTime? ngay, string? coSo, string? buoi, string? keyword, bool xemTatCa = false, string? cheDo = "the")
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = int.TryParse(userIdStr, out var parsed) ? parsed : 0;
        var hoTen = User.FindFirstValue(ClaimTypes.Name) ?? "";

        var lichQuery = _db.LichPhongs
            .Include(l => l.PhongHoc)
            .ThenInclude(p => p!.TrangThietBis)
            .Include(l => l.DangKyPhong)
            .AsQueryable();

        if (role == "GiangVien" && !xemTatCa)
        {
            lichQuery = lichQuery.Where(l =>
                l.TenGiangVien == hoTen ||
                (l.DangKyPhong != null && l.DangKyPhong.NguoiDangKyId == userId));
        }

        var allowWeekGrid = role == "GiangVien" && !xemTatCa;
        var cheDoXem = cheDo switch
        {
            "ds" => "ds",
            "tuan" when allowWeekGrid => "tuan",
            _ => "the"
        };
        var today = DateTime.Today;
        var minDate = today.AddDays(-5);
        var maxDate = today.AddDays(1);
        var defaultDate = today.DayOfWeek == DayOfWeek.Sunday ? maxDate : today;
        var rawDate = (ngay ?? defaultDate).Date;
        var vuotGioiHan = ngay.HasValue && (rawDate < minDate || rawDate > maxDate || rawDate.DayOfWeek == DayOfWeek.Sunday);
        var moc = rawDate;
        if (moc < minDate)
        {
            moc = minDate;
        }
        if (moc > maxDate)
        {
            moc = maxDate;
        }
        if (moc.DayOfWeek == DayOfWeek.Sunday)
        {
            moc = moc.AddDays(1) <= maxDate ? moc.AddDays(1) : moc.AddDays(-1);
        }
        var tuanBatDau = moc.AddDays(-(((int)moc.DayOfWeek + 6) % 7));
        var tuanKetThuc = tuanBatDau.AddDays(6);

        var sundayInWindow = Enumerable.Range(-5, 7)
            .Select(i => today.AddDays(i))
            .First(d => d.DayOfWeek == DayOfWeek.Sunday);

        if (cheDoXem == "tuan")
        {
            lichQuery = lichQuery.Where(l =>
                l.NgayHoc >= tuanBatDau &&
                l.NgayHoc <= tuanKetThuc &&
                l.NgayHoc >= minDate &&
                l.NgayHoc <= maxDate &&
                l.NgayHoc != sundayInWindow);
        }
        else
        {
            lichQuery = lichQuery.Where(l => l.NgayHoc == moc);
        }

        if (!string.IsNullOrWhiteSpace(coSo))
        {
            lichQuery = lichQuery.Where(l => l.PhongHoc != null && l.PhongHoc.CoSo == coSo);
        }

        if (!string.IsNullOrWhiteSpace(buoi))
        {
            lichQuery = lichQuery.Where(l => l.Buoi == buoi);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            lichQuery = lichQuery.Where(l =>
                l.TenLop.Contains(k) ||
                l.MonHoc.Contains(k) ||
                l.TenGiangVien.Contains(k) ||
                (l.PhongHoc != null && l.PhongHoc.MaPhong.Contains(k)));
        }

        var lichList = await lichQuery
            .OrderBy(l => l.NgayHoc)
            .ThenBy(l => l.GioBatDau)
            .ThenBy(l => l.PhongHoc != null ? l.PhongHoc.MaPhong : "")
            .ToListAsync();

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
            Nguon = l.DangKyPhongId.HasValue ? "DangKy" : "LichPhong"
        }).ToList();

        var stripQuery = _db.LichPhongs.Include(l => l.PhongHoc).Include(l => l.DangKyPhong).AsQueryable();
        if (role == "GiangVien" && !xemTatCa)
        {
            stripQuery = stripQuery.Where(l =>
                l.TenGiangVien == hoTen ||
                (l.DangKyPhong != null && l.DangKyPhong.NguoiDangKyId == userId));
        }
        if (!string.IsNullOrWhiteSpace(coSo))
            stripQuery = stripQuery.Where(l => l.PhongHoc != null && l.PhongHoc.CoSo == coSo);
        if (!string.IsNullOrWhiteSpace(buoi))
            stripQuery = stripQuery.Where(l => l.Buoi == buoi);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            stripQuery = stripQuery.Where(l =>
                l.TenLop.Contains(kw) ||
                l.MonHoc.Contains(kw) ||
                l.TenGiangVien.Contains(kw) ||
                (l.PhongHoc != null && l.PhongHoc.MaPhong.Contains(kw)));
        }

        var activeDates = (await stripQuery
            .Where(l => l.NgayHoc >= minDate && l.NgayHoc <= maxDate)
            .Select(l => l.NgayHoc)
            .Distinct()
            .ToListAsync()).Select(d => d.Date).ToHashSet();

        ViewBag.Role = role;
        ViewBag.Ngay = moc.ToString("yyyy-MM-dd");
        ViewBag.SelectedDate = moc;
        ViewBag.MinDate = minDate;
        ViewBag.MaxDate = maxDate;
        ViewBag.VuotGioiHan = vuotGioiHan;
        ViewBag.ActiveDates = activeDates;
        ViewBag.CoSo = coSo;
        ViewBag.Buoi = buoi;
        ViewBag.Keyword = keyword;
        ViewBag.XemTatCa = xemTatCa;
        ViewBag.CheDo = cheDoXem;
        ViewBag.TuanBatDau = tuanBatDau;
        ViewBag.TuanKetThuc = tuanKetThuc;

        return View(items);
    }

    public async Task<IActionResult> AvailableRooms(DateTime? ngay, string? buoi, string? gioBatDau, string? gioKetThuc, string? coSo, string? loaiPhong, int? sucChuaMin)
    {
        var targetDate = (ngay ?? DateTime.Today).Date;
        var selectedBuoi = string.IsNullOrWhiteSpace(buoi) ? "Sáng" : buoi;
        var hasStart = TimeSpan.TryParse(gioBatDau, out var s);
        var start = hasStart ? s : selectedBuoi switch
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
        if (hasStart)
        {
            selectedBuoi = start.TotalHours < 12 ? "Sáng" : (start.TotalHours < 17.5 ? "Chiều" : "Tối");
        }

        ViewBag.Ngay = targetDate.ToString("yyyy-MM-dd");
        ViewBag.Buoi = selectedBuoi;
        ViewBag.GioBatDau = start.ToString(@"hh\:mm");
        ViewBag.GioKetThuc = end.ToString(@"hh\:mm");
        ViewBag.CoSo = coSo;
        ViewBag.LoaiPhong = loaiPhong;
        ViewBag.SucChuaMin = sucChuaMin;

        if (end <= start)
        {
            ViewBag.Error = "Giờ kết thúc phải lớn hơn giờ bắt đầu.";
            return View(new List<PhongHoc>());
        }

        var busyIds = (await _db.LichPhongs
            .Where(l => l.NgayHoc == targetDate && l.GioBatDau < end && start < l.GioKetThuc)
            .Select(l => l.PhongHocId)
            .ToListAsync()).ToHashSet();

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

        return View(available);
    }
}
