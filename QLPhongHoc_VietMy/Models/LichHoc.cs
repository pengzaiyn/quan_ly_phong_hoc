using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLPhongHoc_VietMy.Models;

[Table("LichHoc")]
public class LichHoc
{
    public int Id { get; set; }

    public int PhongHocId { get; set; }

    public int? GiangVienId { get; set; }

    [Required]
    [StringLength(120)]
    public string TenGiangVien { get; set; } = string.Empty;

    [Column(TypeName = "date")]
    public DateTime NgayHoc { get; set; }

    [Required]
    [StringLength(20)]
    public string Buoi { get; set; } = "Sáng"; // Sáng, Chiều, Tối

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

    [StringLength(500)]
    public string? GhiChu { get; set; }

    public int? NguoiTaoId { get; set; }

    public DateTime NgayTao { get; set; } = DateTime.Now;

    public PhongHoc? PhongHoc { get; set; }
    public NguoiDung? GiangVien { get; set; }
    public NguoiDung? NguoiTao { get; set; }
}

