using BaiThi2512.Models;
using BaiThi2512.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<AcademicCohort> AcademicCohorts => Set<AcademicCohort>();
    public DbSet<KhoaNganh> KhoaNganhs => Set<KhoaNganh>();
    public DbSet<ChuongTrinhDaoTao> ChuongTrinhDaoTaos => Set<ChuongTrinhDaoTao>();
    public DbSet<LanguageStandardRule> LanguageStandardRules => Set<LanguageStandardRule>();
    public DbSet<SinhVien> SinhViens => Set<SinhVien>();
    public DbSet<KetQuaNgoaiNgu> KetQuaNgoaiNgus => Set<KetQuaNgoaiNgu>();
    public DbSet<Permission> Permissions => Set<Permission>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AcademicCohort>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<KhoaNganh>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<ChuongTrinhDaoTao>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<SinhVien>().HasIndex(x => x.MaSinhVien).IsUnique();
        builder.Entity<KetQuaNgoaiNgu>().HasIndex(x => x.ExamCode).IsUnique();
        builder.Entity<LanguageStandardRule>()
            .HasIndex(x => new { x.ChuongTrinhDaoTaoId, x.ExamType })
            .IsUnique();
        builder.Entity<Permission>()
            .HasIndex(x => new { x.RoleId, x.Controller, x.Action })
            .IsUnique();

    }
}
