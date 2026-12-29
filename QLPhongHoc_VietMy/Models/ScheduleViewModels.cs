namespace QLPhongHoc_VietMy.Models;

public class TimetableItemViewModel
{
    public DateTime Ngay { get; set; }
    public string Buoi { get; set; } = string.Empty;
    public TimeSpan GioBatDau { get; set; }
    public TimeSpan GioKetThuc { get; set; }
    public int PhongHocId { get; set; }
    public string MaPhong { get; set; } = string.Empty;
    public string TenPhong { get; set; } = string.Empty;
    public string CoSo { get; set; } = string.Empty;
    public int SucChua { get; set; }
    public string? MoTaPhong { get; set; }
    public List<TrangThietBi> ThietBis { get; set; } = new();
    public string TenLop { get; set; } = string.Empty;
    public string MonHoc { get; set; } = string.Empty;
    public string TenGiangVien { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
    public string Nguon { get; set; } = "LichPhong";
}

public class RoomUsageStatItem
{
    public string MaPhong { get; set; } = string.Empty;
    public string TenPhong { get; set; } = string.Empty;
    public string CoSo { get; set; } = string.Empty;
    public int SoLuotLichPhong { get; set; }
    public int SoLuotDangKy { get; set; }
    public int TongLuot => SoLuotLichPhong + SoLuotDangKy;
}

public class StatisticsViewModel
{
    public string Ky { get; set; } = "thang";
    public DateTime Moc { get; set; } = DateTime.Today;
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public int TongSoPhong { get; set; }
    public int TongLuotSuDung { get; set; }
    public string PhongDungNhieuNhat { get; set; } = "--";
    public int SoThietBiSuCo { get; set; }
    public int ThietBiTot { get; set; }
    public int ThietBiDangSua { get; set; }
    public int ThietBiHong { get; set; }
    public List<RoomUsageStatItem> LuotTheoPhong { get; set; } = new();
    public List<TrangThietBi> DanhSachThietBiSuCo { get; set; } = new();
}

public class BusySlotDetailViewModel
{
    public string Buoi { get; set; } = string.Empty;
    public TimeSpan GioBatDau { get; set; }
    public TimeSpan GioKetThuc { get; set; }
    public string TenLop { get; set; } = string.Empty;
    public string MonHoc { get; set; } = string.Empty;
    public string TenGiangVien { get; set; } = string.Empty;
    public string? LyDo { get; set; }
    public string? GhiChu { get; set; }
    public bool LaTuDonDangKy { get; set; }
}

public class AvailableRoomCardViewModel
{
    public PhongHoc PhongHoc { get; set; } = new();
    public string TrangThaiHienTai { get; set; } = "Trong";
    public string? LopHienTai { get; set; }
    public string? MonHienTai { get; set; }
    public TimeSpan? BanTuGio { get; set; }
    public TimeSpan? BanDenGio { get; set; }
    public TimeSpan? TrongTuGio { get; set; }
    public TimeSpan? TrongDenGio { get; set; }
    public string? LopTiepTheo { get; set; }
    public List<BusySlotDetailViewModel> LichDangBan { get; set; } = new();
    public List<BusySlotDetailViewModel> LichSapToi { get; set; } = new();
}

