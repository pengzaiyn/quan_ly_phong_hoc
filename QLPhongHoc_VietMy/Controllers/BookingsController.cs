using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Data;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Controllers;

public class BookingsController : Controller
{
    private readonly ApplicationDbContext _db;

    public BookingsController(ApplicationDbContext db)
    {
        _db = db;
    }

    private int GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }

    private async Task<bool> IsRoomBusyAsync(int phongHocId, DateTime ngay, TimeSpan start, TimeSpan end)
    {
        return await _db.LichPhongs.AnyAsync(l =>
            l.PhongHocId == phongHocId &&
            l.NgayHoc == ngay.Date &&
            l.GioBatDau < end &&
            start < l.GioKetThuc);
    }

    private async Task LoadActiveRoomsAsync()
    {
        ViewBag.PhongHocs = await _db.PhongHocs
            .Where(p => p.TrangThai == "HoatDong")
            .OrderBy(p => p.CoSo)
            .ThenBy(p => p.MaPhong)
            .ToListAsync();
    }

    private static string ResolveBuoi(TimeSpan start)
    {
        if (start.TotalHours < 12) return "Sáng";
        if (start.TotalHours < 17.5) return "Chiều";
        return "Tối";
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Create(int? phongHocId, DateTime? ngay, string? buoi, string? gioBatDau, string? gioKetThuc)
    {
        if (User.IsInRole("Admin"))
            return RedirectToAction(nameof(Approve));

        await LoadActiveRoomsAsync();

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
            selectedBuoi = ResolveBuoi(start);

        return View(new DangKyPhong
        {
            PhongHocId = phongHocId ?? 0,
            NgaySuDung = ngay ?? DateTime.Today,
            Buoi = selectedBuoi,
            GioBatDau = start,
            GioKetThuc = end
        });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DangKyPhong model)
    {
        if (User.IsInRole("Admin"))
            return RedirectToAction(nameof(Approve));

        var isLecturer = User.Identity?.IsAuthenticated == true && User.IsInRole("GiangVien");
        ModelState.Remove(nameof(DangKyPhong.TrangThai));
        ModelState.Remove(nameof(DangKyPhong.TenLop));

        if (isLecturer)
        {
            model.NguoiDangKyId = GetCurrentUserId();
            model.TenNguoiDangKy = null;
            model.MaNguoiDangKy = null;
            model.LienHe = null;
        }
        else
        {
            model.NguoiDangKyId = null;
            model.TenNguoiDangKy = model.TenNguoiDangKy?.Trim();
            model.MaNguoiDangKy = model.MaNguoiDangKy?.Trim();
            model.LienHe = model.LienHe?.Trim();

            if (string.IsNullOrWhiteSpace(model.TenNguoiDangKy))
                ModelState.AddModelError(nameof(DangKyPhong.TenNguoiDangKy), "Vui lòng nhập họ và tên sinh viên.");
            if (string.IsNullOrWhiteSpace(model.MaNguoiDangKy))
                ModelState.AddModelError(nameof(DangKyPhong.MaNguoiDangKy), "Vui lòng nhập mã số sinh viên (MSSV).");
            if (string.IsNullOrWhiteSpace(model.LienHe))
                ModelState.AddModelError(nameof(DangKyPhong.LienHe), "Vui lòng nhập email hoặc số điện thoại liên hệ.");
        }

        if (model.PhongHocId <= 0)
            ModelState.AddModelError(nameof(DangKyPhong.PhongHocId), "Vui lòng chọn phòng học.");

        if (model.NgaySuDung.Date < DateTime.Today)
            ModelState.AddModelError(nameof(DangKyPhong.NgaySuDung), "Không thể đăng ký ngày trong quá khứ.");

        if (model.GioKetThuc <= model.GioBatDau)
            ModelState.AddModelError(nameof(DangKyPhong.GioKetThuc), "Giờ kết thúc phải lớn hơn giờ bắt đầu.");

        model.NgaySuDung = model.NgaySuDung.Date;
        model.Buoi = ResolveBuoi(model.GioBatDau);
        model.TenLop = string.IsNullOrWhiteSpace(model.TenLop)
            ? (isLecturer
                ? (User.FindFirstValue("MaSo") ?? "Giảng viên")
                : (string.IsNullOrWhiteSpace(model.MaNguoiDangKy) ? "Sinh viên" : model.MaNguoiDangKy))
            : model.TenLop.Trim();
        model.MonHoc = model.MonHoc?.Trim() ?? string.Empty;
        model.LyDo = model.LyDo?.Trim() ?? string.Empty;
        model.GhiChu = model.GhiChu?.Trim();

        var room = await _db.PhongHocs.FindAsync(model.PhongHocId);
        if (room == null || room.TrangThai != "HoatDong")
            ModelState.AddModelError(nameof(DangKyPhong.PhongHocId), "Phòng học hiện không hoạt động hoặc đang bảo trì.");

        if (ModelState.IsValid && await IsRoomBusyAsync(model.PhongHocId, model.NgaySuDung, model.GioBatDau, model.GioKetThuc))
            ModelState.AddModelError("", "Phòng học đã có lịch trong khung giờ này. Vui lòng chọn phòng hoặc giờ khác.");

        if (ModelState.IsValid)
        {
            bool hasDuplicatePending;
            if (isLecturer)
            {
                var currentUserId = model.NguoiDangKyId ?? 0;
                hasDuplicatePending = await _db.DangKyPhongs.AnyAsync(d =>
                    d.TrangThai == "ChoDuyet" &&
                    d.PhongHocId == model.PhongHocId &&
                    d.NgaySuDung == model.NgaySuDung &&
                    d.NguoiDangKyId == currentUserId &&
                    d.GioBatDau < model.GioKetThuc &&
                    model.GioBatDau < d.GioKetThuc);
            }
            else
            {
                var maSo = model.MaNguoiDangKy ?? string.Empty;
                var lienHe = model.LienHe ?? string.Empty;
                hasDuplicatePending = await _db.DangKyPhongs.AnyAsync(d =>
                    d.TrangThai == "ChoDuyet" &&
                    d.PhongHocId == model.PhongHocId &&
                    d.NgaySuDung == model.NgaySuDung &&
                    d.NguoiDangKyId == null &&
                    (d.MaNguoiDangKy == maSo || d.LienHe == lienHe) &&
                    d.GioBatDau < model.GioKetThuc &&
                    model.GioBatDau < d.GioKetThuc);
            }

            if (hasDuplicatePending)
                ModelState.AddModelError("", "Bạn đã có đơn đang chờ duyệt cho phòng và khung giờ này.");
        }

        if (!ModelState.IsValid)
        {
            await LoadActiveRoomsAsync();
            return View(model);
        }

        model.TrangThai = "ChoDuyet";
        model.NgayTao = DateTime.Now;
        _db.DangKyPhongs.Add(model);
        await _db.SaveChangesAsync();

        if (isLecturer)
        {
            TempData["Success"] = $"Đã gửi đơn đăng ký #{model.Id} thành công. Vui lòng chờ Quản trị viên duyệt.";
            return RedirectToAction(nameof(MyBookings));
        }

        TempData["Success"] = $"Đã gửi đơn đăng ký thành công! Mã đơn của bạn là #{model.Id} (MSSV: {model.MaNguoiDangKy}). Hãy lưu lại mã đơn để tra cứu hoặc hủy đơn.";
        return RedirectToAction(nameof(Track), new { maDon = model.Id, maSo = model.MaNguoiDangKy });
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Track(int? maDon, string? maSo)
    {
        ViewBag.MaDon = maDon;
        ViewBag.MaSo = maSo;
        ViewBag.DaTim = maDon.HasValue || !string.IsNullOrWhiteSpace(maSo);

        if (!maDon.HasValue && string.IsNullOrWhiteSpace(maSo))
            return View(new List<DangKyPhong>());

        var key = maSo?.Trim() ?? "";
        DangKyPhong? found = null;

        if (maDon.HasValue && !string.IsNullOrWhiteSpace(key))
        {
            found = await _db.DangKyPhongs
                .Include(d => d.PhongHoc)
                .FirstOrDefaultAsync(d =>
                    d.Id == maDon.Value &&
                    d.NguoiDangKyId == null &&
                    (d.MaNguoiDangKy == key || d.LienHe == key));
        }
        else
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ cả Mã đơn và MSSV (hoặc Email/SĐT đã đăng ký).";
            return View(new List<DangKyPhong>());
        }

        var result = found != null ? new List<DangKyPhong> { found } : new List<DangKyPhong>();
        return View(result);
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelGuest(int id, string? maSo)
    {
        var key = maSo?.Trim() ?? "";
        var item = await _db.DangKyPhongs.FirstOrDefaultAsync(d =>
            d.Id == id &&
            d.NguoiDangKyId == null &&
            !string.IsNullOrEmpty(key) &&
            (d.MaNguoiDangKy == key || d.LienHe == key));

        if (item == null)
        {
            TempData["Error"] = "Không tìm thấy đơn hoặc thông tin xác thực không khớp.";
            return RedirectToAction(nameof(Track));
        }

        if (item.TrangThai != "ChoDuyet")
        {
            TempData["Error"] = "Chỉ có thể hủy đơn đang ở trạng thái Chờ duyệt.";
            return RedirectToAction(nameof(Track), new { maDon = id, maSo = key });
        }

        item.TrangThai = "DaHuy";
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã hủy đơn đăng ký #{id}.";
        return RedirectToAction(nameof(Track), new { maDon = id, maSo = key });
    }

    [Authorize(Roles = "GiangVien")]
    public async Task<IActionResult> MyBookings(string? trangThai)
    {
        var userId = GetCurrentUserId();
        var query = _db.DangKyPhongs
            .Include(d => d.PhongHoc)
            .Where(d => d.NguoiDangKyId == userId);

        if (!string.IsNullOrWhiteSpace(trangThai))
            query = query.Where(d => d.TrangThai == trangThai);

        ViewBag.TrangThai = trangThai;
        var list = await query.OrderByDescending(d => d.NgayTao).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = "GiangVien")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = GetCurrentUserId();
        var item = await _db.DangKyPhongs.FirstOrDefaultAsync(d => d.Id == id && d.NguoiDangKyId == userId);
        if (item == null) return NotFound();

        if (item.TrangThai != "ChoDuyet")
        {
            TempData["Error"] = "Chỉ có thể hủy đơn đang ở trạng thái Chờ duyệt.";
            return RedirectToAction(nameof(MyBookings));
        }

        item.TrangThai = "DaHuy";
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã hủy đơn đăng ký phòng.";
        return RedirectToAction(nameof(MyBookings));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(string? trangThai = "ChoDuyet")
    {
        var query = _db.DangKyPhongs
            .Include(d => d.PhongHoc)
            .Include(d => d.NguoiDangKy)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "All")
            query = query.Where(d => d.TrangThai == trangThai);

        ViewBag.TrangThai = trangThai;
        var list = await query.OrderByDescending(d => d.NgayTao).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveConfirm(int id)
    {
        var item = await _db.DangKyPhongs
            .Include(d => d.PhongHoc)
            .Include(d => d.NguoiDangKy)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (item == null) return NotFound();

        if (item.TrangThai != "ChoDuyet")
        {
            TempData["Error"] = "Đơn này đã được xử lý trước đó.";
            return RedirectToAction(nameof(Approve));
        }

        if (item.NgaySuDung.Date < DateTime.Today)
        {
            TempData["Error"] = "Không thể duyệt đơn có ngày sử dụng đã qua.";
            return RedirectToAction(nameof(Approve));
        }

        if (item.PhongHoc == null || item.PhongHoc.TrangThai != "HoatDong")
        {
            TempData["Error"] = "Không thể duyệt vì phòng học đang bảo trì hoặc ngừng hoạt động.";
            return RedirectToAction(nameof(Approve));
        }

        if (await IsRoomBusyAsync(item.PhongHocId, item.NgaySuDung, item.GioBatDau, item.GioKetThuc))
        {
            TempData["Error"] = "Phòng đã có lịch sử dụng trùng khung giờ này.";
            return RedirectToAction(nameof(Approve));
        }

        var adminId = GetCurrentUserId();
        item.TrangThai = "DaDuyet";
        item.NguoiDuyetId = adminId;
        item.NgayDuyet = DateTime.Now;

        var ghiChuLich = string.IsNullOrWhiteSpace(item.GhiChu)
            ? $"Đăng ký: {item.LyDo}"
            : $"{item.LyDo} ({item.GhiChu})";

        var tenNguoi = item.NguoiDangKy != null
            ? item.NguoiDangKy.HoTen
            : $"{item.TenNguoiDangKy} (SV - {item.MaNguoiDangKy})";

        var lichPhong = new LichPhong
        {
            PhongHocId = item.PhongHocId,
            DangKyPhongId = item.Id,
            TenGiangVien = tenNguoi,
            NgayHoc = item.NgaySuDung.Date,
            Buoi = item.Buoi,
            GioBatDau = item.GioBatDau,
            GioKetThuc = item.GioKetThuc,
            TenLop = item.TenLop,
            MonHoc = item.MonHoc,
            GhiChu = ghiChuLich,
            NguoiTaoId = adminId,
            NgayTao = DateTime.Now
        };
        _db.LichPhongs.Add(lichPhong);

        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã duyệt đơn đăng ký phòng {item.PhongHoc.MaPhong} và tự động thêm vào Lịch phòng.";
        return RedirectToAction(nameof(Approve));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? lyDoTuChoi)
    {
        var item = await _db.DangKyPhongs.FindAsync(id);
        if (item == null) return NotFound();

        if (item.TrangThai != "ChoDuyet")
        {
            TempData["Error"] = "Đơn này đã được xử lý trước đó.";
            return RedirectToAction(nameof(Approve));
        }

        if (item.NgaySuDung.Date < DateTime.Today)
        {
            TempData["Error"] = "Không thể duyệt đơn có ngày sử dụng đã qua.";
            return RedirectToAction(nameof(Approve));
        }

        item.TrangThai = "TuChoi";
        item.LyDoTuChoi = string.IsNullOrWhiteSpace(lyDoTuChoi) ? "Không đáp ứng điều kiện sử dụng phòng" : lyDoTuChoi.Trim();
        item.NguoiDuyetId = GetCurrentUserId();
        item.NgayDuyet = DateTime.Now;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã từ chối đơn đăng ký phòng.";
        return RedirectToAction(nameof(Approve));
    }
}
