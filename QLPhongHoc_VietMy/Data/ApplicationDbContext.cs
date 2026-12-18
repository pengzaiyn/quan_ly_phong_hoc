using Microsoft.EntityFrameworkCore;
using QLPhongHoc_VietMy.Models;

namespace QLPhongHoc_VietMy.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<PhongHoc> PhongHocs => Set<PhongHoc>();
    public DbSet<TrangThietBi> TrangThietBis => Set<TrangThietBi>();
    public DbSet<LichPhong> LichPhongs => Set<LichPhong>();
    public DbSet<DangKyPhong> DangKyPhongs => Set<DangKyPhong>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<LichPhong>()
            .HasOne(l => l.DangKyPhong)
            .WithMany()
            .HasForeignKey(l => l.DangKyPhongId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<LichPhong>()
            .HasOne(l => l.NguoiTao)
            .WithMany()
            .HasForeignKey(l => l.NguoiTaoId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<DangKyPhong>()
            .HasOne(d => d.NguoiDangKy)
            .WithMany()
            .HasForeignKey(d => d.NguoiDangKyId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<DangKyPhong>()
            .HasOne(d => d.NguoiDuyet)
            .WithMany()
            .HasForeignKey(d => d.NguoiDuyetId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
