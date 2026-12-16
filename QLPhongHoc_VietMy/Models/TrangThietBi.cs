using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLPhongHoc_VietMy.Models;

[Table("TrangThietBi")]
public class TrangThietBi
{
    public int Id { get; set; }

    public int PhongHocId { get; set; }

    [Required]
    [StringLength(150)]
    public string TenThietBi { get; set; } = string.Empty;

    [Range(0, 1000)]
    public int SoLuong { get; set; }

    [Required]
    [StringLength(30)]
    public string TinhTrang { get; set; } = "Tot"; // Tot, Hong, DangSuaChua

    [StringLength(255)]
    public string? GhiChu { get; set; }

    public DateTime NgayCapNhat { get; set; } = DateTime.Now;

    public PhongHoc? PhongHoc { get; set; }
}

