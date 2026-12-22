using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLPhongHoc_VietMy.Models;

[Table("DangKyPhong")]
public class DangKyPhong
{
    public int Id { get; set; }

    public int PhongHocId { get; set; }

    public int? NguoiDangKyId { get; set; }

    [StringLength(120)]
    public string? TenNguoiDangKy { get; set; }

    [StringLength(30)]
    public string? MaNguoiDangKy { get; set; }

    [StringLength(150)]
    public string? LienHe { get; set; }

    [Column(TypeName = "date")]
    public DateTime NgaySuDung { get; set; }

    [Required]
    [StringLength(20)]
    public string Buoi { get; set; } = "Sáng";

    [Column(TypeName = "time(0)")]
    public TimeSpan GioBatDau { get; set; }

    [Column(TypeName = "time(0)")]
    public TimeSpan GioKetThuc { get; set; }

    [Required]
    [StringLength(150)]
    public string TenLop { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string MonHoc { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string LyDo { get; set; } = string.Empty;

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [Required]
    [StringLength(30)]
    public string TrangThai { get; set; } = "ChoDuyet";

    [StringLength(300)]
    public string? LyDoTuChoi { get; set; }

    public int? NguoiDuyetId { get; set; }

    public DateTime? NgayDuyet { get; set; }

    public DateTime NgayTao { get; set; } = DateTime.Now;

    public PhongHoc? PhongHoc { get; set; }
    public NguoiDung? NguoiDangKy { get; set; }
    public NguoiDung? NguoiDuyet { get; set; }
}
