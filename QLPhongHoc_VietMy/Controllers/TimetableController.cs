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

    public async Task<IActionResult> AvailableRooms(DateTime? ngay, string? buoi, string? gioBatDau, string? gioKetThuc, string? coSo, string? loaiPhong, int? sucChuaMin, string? trangThaiLoc)
    {
        var now = DateTime.Now;
        var targetDate = (ngay ?? now.Date).Date;
        var hasBuoiParam = !string.IsNullOrWhiteSpace(buoi);
        var hasStart = TimeSpan.TryParse(gioBatDau, out var s);
        var hasEnd = TimeSpan.TryParse(gioKetThuc, out var e);

        string selectedBuoi;
        TimeSpan start;
        TimeSpan end;

        if (!hasBuoiParam && !hasStart && !hasEnd && targetDate == now.Date)
        {
            var cur = new TimeSpan(now.Hour, now.Minute, 0);
            if (cur < new TimeSpan(7, 30, 0))
            {
                selectedBuoi = "Sáng";
                start = new TimeSpan(7, 30, 0);
                end = new TimeSpan(11, 30, 0);
            }
            else if (cur < new TimeSpan(11, 0, 0))
            {
                selectedBuoi = "Sáng";
                start = cur;
                end = new TimeSpan(11, 30, 0);
            }
            else if (cur < new TimeSpan(13, 0, 0))
            {
                selectedBuoi = "Chiều";
                start = new TimeSpan(13, 0, 0);
                end = new TimeSpan(17, 0, 0);
            }
            else if (cur < new TimeSpan(16, 30, 0))
            {
                selectedBuoi = "Chiều";
                start = cur;
                end = new TimeSpan(17, 0, 0);
            }
            else if (cur < new TimeSpan(18, 30, 0))
            {
                selectedBuoi = "Tối";
                start = new TimeSpan(18, 30, 0);
                end = new TimeSpan(21, 30, 0);
            }
            else if (cur < new TimeSpan(21, 0, 0))
            {
                selectedBuoi = "Tối";
                start = cur;
                end = new TimeSpan(21, 30, 0);
            }
            else
            {
                selectedBuoi = "Sáng";
                start = new TimeSpan(7, 30, 0);
                end = new TimeSpan(11, 30, 0);
            }
        }
        else
        {
            selectedBuoi = hasBuoiParam ? buoi! : "Sáng";
            start = hasStart ? s : selectedBuoi switch
            {
                "Chiều" => new TimeSpan(13, 0, 0),
                "Tối" => new TimeSpan(18, 30, 0),
                _ => new TimeSpan(7, 30, 0)
            };
            end = hasEnd ? e : selectedBuoi switch
            {
                "Chiều" => new TimeSpan(17, 0, 0),
                "Tối" => new TimeSpan(21, 30, 0),
                _ => new TimeSpan(11, 30, 0)
            };
            if (hasStart)
            {
                selectedBuoi = start.TotalHours < 12 ? "Sáng" : (start.TotalHours < 17.5 ? "Chiều" : "Tối");
            }
        }

        var activeStatusFilter = trangThaiLoc is "Trong" or "Ban" or "BaoTri" ? trangThaiLoc : string.Empty;

        ViewBag.Ngay = targetDate.ToString("yyyy-MM-dd");
        ViewBag.Buoi = selectedBuoi;
        ViewBag.GioBatDau = start.ToString(@"hh\:mm");
        ViewBag.GioKetThuc = end.ToString(@"hh\:mm");
        ViewBag.CoSo = coSo;
        ViewBag.LoaiPhong = loaiPhong;
        ViewBag.SucChuaMin = sucChuaMin;
        ViewBag.TrangThaiLoc = activeStatusFilter;
        ViewBag.CountTatCa = 0;
        ViewBag.CountTrong = 0;
        ViewBag.CountBan = 0;
        ViewBag.CountBaoTri = 0;

        if (end <= start)
        {
            ViewBag.Error = "Giờ kết thúc phải lớn hơn giờ bắt đầu.";
            return View(new List<AvailableRoomCardViewModel>());
        }

        var daySchedules = await _db.LichPhongs
            .Include(l => l.DangKyPhong)
            .Where(l => l.NgayHoc == targetDate)
            .OrderBy(l => l.GioBatDau)
            .Select(l => new
            {
                l.PhongHocId,
                l.Buoi,
                l.GioBatDau,
                l.GioKetThuc,
                l.TenLop,
                l.MonHoc,
                l.TenGiangVien,
                l.GhiChu,
                l.DangKyPhongId,
                LyDoDangKy = l.DangKyPhong != null ? l.DangKyPhong.LyDo : null
            })
            .ToListAsync();

        var scheduleMap = daySchedules
            .GroupBy(l => l.PhongHocId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var query = _db.PhongHocs
            .Include(p => p.TrangThietBis)
            .Where(p => p.TrangThai != "NgungHoatDong");

        if (!string.IsNullOrWhiteSpace(coSo))
            query = query.Where(p => p.CoSo == coSo);

        if (!string.IsNullOrWhiteSpace(loaiPhong))
            query = query.Where(p => p.LoaiPhong == loaiPhong);

        if (sucChuaMin.HasValue && sucChuaMin.Value > 0)
            query = query.Where(p => p.SucChua >= sucChuaMin.Value);

        var rooms = await query.OrderBy(p => p.CoSo).ThenBy(p => p.MaPhong).ToListAsync();
        var cards = new List<AvailableRoomCardViewModel>();

        foreach (var room in rooms)
        {
            var card = new AvailableRoomCardViewModel { PhongHoc = room };

            if (room.TrangThai == "BaoTri")
            {
                card.TrangThaiHienTai = "BaoTri";
                cards.Add(card);
                continue;
            }

            if (scheduleMap.TryGetValue(room.Id, out var list))
            {
                var overlapping = list
                    .Where(l => l.GioBatDau < end && start < l.GioKetThuc)
                    .OrderBy(l => l.GioBatDau)
                    .ToList();

                if (overlapping.Count > 0)
                {
                    var first = overlapping[0];
                    card.TrangThaiHienTai = "Ban";
                    card.LopHienTai = first.TenLop;
                    card.MonHienTai = first.MonHoc;
                    card.BanTuGio = first.GioBatDau;
                    card.BanDenGio = overlapping.Max(l => l.GioKetThuc);
                    card.LichDangBan = overlapping.Select(l => new BusySlotDetailViewModel
                    {
                        Buoi = l.Buoi,
                        GioBatDau = l.GioBatDau,
                        GioKetThuc = l.GioKetThuc,
                        TenLop = l.TenLop,
                        MonHoc = l.MonHoc,
                        TenGiangVien = l.TenGiangVien,
                        LyDo = l.DangKyPhongId.HasValue
                            ? (string.IsNullOrWhiteSpace(l.LyDoDangKy) ? "Đăng ký mượn phòng (đã duyệt)" : l.LyDoDangKy)
                            : "Lịch học chính khóa theo thời khóa biểu",
                        GhiChu = l.GhiChu,
                        LaTuDonDangKy = l.DangKyPhongId.HasValue
                    }).ToList();

                    var freeAt = card.BanDenGio.Value;
                    var upcoming = list.Where(l => l.GioBatDau >= card.BanDenGio.Value && !overlapping.Contains(l)).ToList();
                    foreach (var u in upcoming)
                    {
                        if (u.GioBatDau <= freeAt)
                        {
                            if (u.GioKetThuc > freeAt)
                                freeAt = u.GioKetThuc;
                        }
                        else
                        {
                            card.TrongDenGio = u.GioBatDau;
                            card.LopTiepTheo = u.TenLop;
                            break;
                        }
                    }
                    card.TrongTuGio = freeAt;

                    card.LichSapToi = upcoming.Select(l => new BusySlotDetailViewModel
                    {
                        Buoi = l.Buoi,
                        GioBatDau = l.GioBatDau,
                        GioKetThuc = l.GioKetThuc,
                        TenLop = l.TenLop,
                        MonHoc = l.MonHoc,
                        TenGiangVien = l.TenGiangVien,
                        LyDo = l.DangKyPhongId.HasValue
                            ? (string.IsNullOrWhiteSpace(l.LyDoDangKy) ? "Đăng ký mượn phòng (đã duyệt)" : l.LyDoDangKy)
                            : "Lịch học chính khóa theo thời khóa biểu",
                        GhiChu = l.GhiChu,
                        LaTuDonDangKy = l.DangKyPhongId.HasValue
                    }).ToList();
                }
                else
                {
                    card.TrangThaiHienTai = "Trong";
                    var next = list.FirstOrDefault(l => l.GioBatDau >= end);
                    if (next != null)
                    {
                        card.TrongDenGio = next.GioBatDau;
                        card.LopTiepTheo = next.TenLop;
                    }
                }
            }
            else
            {
                card.TrangThaiHienTai = "Trong";
            }

            cards.Add(card);
        }

        ViewBag.CountTatCa = cards.Count;
        ViewBag.CountTrong = cards.Count(c => c.TrangThaiHienTai == "Trong");
        ViewBag.CountBan = cards.Count(c => c.TrangThaiHienTai == "Ban");
        ViewBag.CountBaoTri = cards.Count(c => c.TrangThaiHienTai == "BaoTri");

        var ordered = cards
            .OrderBy(c => c.TrangThaiHienTai switch { "Trong" => 0, "Ban" => 1, _ => 2 })
            .ThenBy(c => c.PhongHoc.CoSo)
            .ThenBy(c => c.PhongHoc.MaPhong);

        var result = string.IsNullOrEmpty(activeStatusFilter)
            ? ordered.ToList()
            : ordered.Where(c => c.TrangThaiHienTai == activeStatusFilter).ToList();

        return View(result);
    }
}
