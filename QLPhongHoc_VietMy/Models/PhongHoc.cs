using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLPhongHoc_VietMy.Models;

[Table("PhongHoc")]
public class PhongHoc
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string MaPhong { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string TenPhong { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string CoSo { get; set; } = "Dinhle"; // Phúc diễn, Dinhle, Cầu Giấy, Online

    [Required]
    [StringLength(50)]
    public string LoaiPhong { get; set; } = "Lý thuyết";

    [Range(1, 500)]
    public int SucChua { get; set; } = 40;

    [Required]
    [StringLength(30)]
    public string TrangThai { get; set; } = "HoatDong"; // HoatDong, BaoTri, NgungHoatDong

    [StringLength(255)]
    public string? MoTa { get; set; }

    public ICollection<TrangThietBi> TrangThietBis { get; set; } = new List<TrangThietBi>();
}

