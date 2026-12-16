using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLPhongHoc_VietMy.Models;

[Table("NguoiDung")]
public class NguoiDung
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã số")]
    [StringLength(30)]
    public string MaSo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
    [StringLength(120)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    public string MatKhauHash { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string VaiTro { get; set; } = "SinhVien"; // Admin, GiangVien, SinhVien

    public bool TrangThai { get; set; } = true; // true: Hoạt động, false: Đã khóa

    public DateTime NgayTao { get; set; } = DateTime.Now;
}

