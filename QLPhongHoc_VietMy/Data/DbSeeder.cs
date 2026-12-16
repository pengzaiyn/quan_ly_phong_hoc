using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Data;

public static class DbSeeder
{
    private static readonly PasswordHasher<NguoiDung> Hasher = new();

    public static string HashPassword(NguoiDung user, string plainPassword)
        => Hasher.HashPassword(user, plainPassword);

    public static bool VerifyPassword(NguoiDung user, string plainPassword)
    {
        // Hỗ trợ cả dữ liệu seed từ file .sql ban đầu (HASH_123456)
        if (user.MatKhauHash == "HASH_123456" && plainPassword == "123456")
            return true;

        var result = Hasher.VerifyHashedPassword(user, user.MatKhauHash, plainPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public static async Task EnsureSeededAsync(ApplicationDbContext db)
    {
        try
        {
            var placeholderUsers = await db.NguoiDungs
                .Where(u => u.MatKhauHash == "HASH_123456")
                .ToListAsync();

            foreach (var u in placeholderUsers)
            {
                u.MatKhauHash = HashPassword(u, "123456");
            }

            if (placeholderUsers.Count > 0)
                await db.SaveChangesAsync();
        }
        catch
        {
            // Bỏ qua nếu CSDL chưa được tạo từ script SQL
        }
    }
}

