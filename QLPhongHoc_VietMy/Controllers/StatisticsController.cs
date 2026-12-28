using System.Text;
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

    private async Task<StatisticsViewModel> BuildStatisticsAsync(string ky, DateTime? moc)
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
            SoLuotLichPhong = fixedCounts.GetValueOrDefault(p.Id, 0),
            SoLuotDangKy = bookingCounts.GetValueOrDefault(p.Id, 0)
        })
        .OrderByDescending(x => x.TongLuot)
        .ThenBy(x => x.MaPhong)
        .ToList();

        var thietBis = await _db.TrangThietBis.Include(t => t.PhongHoc).ToListAsync();
        var topRoom = roomStats.FirstOrDefault(x => x.TongLuot > 0);

        return new StatisticsViewModel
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
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";

        return value;
    }

    public async Task<IActionResult> Index(string ky = "thang", DateTime? moc = null)
    {
        var vm = await BuildStatisticsAsync(ky, moc);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string ky = "thang", DateTime? moc = null)
    {
        var vm = await BuildStatisticsAsync(ky, moc);
        var tenKy = vm.Ky switch
        {
            "tuan" => "Theo tuần",
            "nam" => "Theo năm",
            _ => "Theo tháng"
        };

        var sb = new StringBuilder();
        sb.AppendLine("BÁO CÁO THỐNG KÊ SỬ DỤNG PHÒNG HỌC VÀ TRANG THIẾT BỊ");
        sb.AppendLine($"Kỳ thống kê,{EscapeCsv(tenKy)}");
        sb.AppendLine($"Từ ngày,{vm.TuNgay:dd/MM/yyyy}");
        sb.AppendLine($"Đến ngày,{vm.DenNgay:dd/MM/yyyy}");
        sb.AppendLine($"Tổng số phòng học,{vm.TongSoPhong}");
        sb.AppendLine($"Tổng lượt sử dụng,{vm.TongLuotSuDung}");
        sb.AppendLine($"Phòng dùng nhiều nhất,{EscapeCsv(vm.PhongDungNhieuNhat)}");
        sb.AppendLine($"Số mục thiết bị sự cố,{vm.SoThietBiSuCo}");
        sb.AppendLine();

        sb.AppendLine("1. THỐNG KÊ LƯỢT SỬ DỤNG THEO PHÒNG HỌC");
        sb.AppendLine("Mã phòng,Tên phòng,Cơ sở,Lịch cố định,Từ đơn đăng ký,Tổng lượt");
        foreach (var r in vm.LuotTheoPhong)
        {
            var coSoText = r.CoSo == "Dinhle" ? "Đinh lê" : r.CoSo;
            sb.AppendLine($"{EscapeCsv(r.MaPhong)},{EscapeCsv(r.TenPhong)},{EscapeCsv(coSoText)},{r.SoLuotLichPhong},{r.SoLuotDangKy},{r.TongLuot}");
        }
        sb.AppendLine();

        sb.AppendLine("2. DANH SÁCH TRANG THIẾT BỊ ĐANG HỎNG / CẦN SỬA CHỮA");
        sb.AppendLine("Phòng,Tên thiết bị,Số lượng,Tình trạng,Ghi chú");
        if (vm.DanhSachThietBiSuCo.Count == 0)
        {
            sb.AppendLine("Tất cả trang thiết bị đều đang hoạt động tốt,,,,");
        }
        else
        {
            foreach (var tb in vm.DanhSachThietBiSuCo)
            {
                var tinhTrangText = tb.TinhTrang == "DangSuaChua" ? "Đang sửa chữa" : "Hỏng";
                sb.AppendLine($"{EscapeCsv(tb.PhongHoc?.MaPhong)},{EscapeCsv(tb.TenThietBi)},{tb.SoLuong},{EscapeCsv(tinhTrangText)},{EscapeCsv(tb.GhiChu ?? "--")}");
            }
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var bytes = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, bytes, preamble.Length, body.Length);

        var fileName = $"thong-ke-phong-hoc-{vm.Ky}-{vm.TuNgay:yyyyMMdd}-{vm.DenNgay:yyyyMMdd}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }
}
