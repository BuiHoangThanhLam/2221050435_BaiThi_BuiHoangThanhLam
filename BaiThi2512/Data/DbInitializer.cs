using BaiThi2512.Models;
using BaiThi2512.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Data;

public sealed class DbInitializer(
    ApplicationDbContext db,
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration,
    ILogger<DbInitializer> logger)
{
    private static readonly string[] CoreRoles = ["Administrator", "Staff", "Student"];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        foreach (var roleName in CoreRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Không thể khởi tạo vai trò {roleName}: {string.Join("; ", roleResult.Errors.Select(x => x.Description))}");
                }
            }
        }

        await SeedBusinessDataAsync(cancellationToken);
        await SeedAdministratorAsync();
        await SeedStaffPermissionsAsync(cancellationToken);
    }

    private async Task SeedBusinessDataAsync(CancellationToken cancellationToken)
    {
        if (await db.KhoaNganhs.AnyAsync(cancellationToken))
        {
            return;
        }

        // Dữ liệu minh họa phản ánh các nhóm ngành đào tạo phổ biến tại HUMG.
        var cohort67 = new AcademicCohort { Code = "K67", Name = "Khóa 67", StartYear = 2022 };
        var cohort68 = new AcademicCohort { Code = "K68", Name = "Khóa 68", StartYear = 2023 };
        db.AcademicCohorts.AddRange(cohort67, cohort68);

        var mining = new KhoaNganh { Code = "KHAITHAC", Name = "Kỹ thuật mỏ", FacultyName = "Khoa Mỏ" };
        var it = new KhoaNganh { Code = "CNTT", Name = "Công nghệ thông tin", FacultyName = "Khoa Công nghệ thông tin" };
        var geology = new KhoaNganh { Code = "DCHAT", Name = "Kỹ thuật địa chất", FacultyName = "Khoa Khoa học và Kỹ thuật Địa chất" };
        db.KhoaNganhs.AddRange(mining, it, geology);

        var programs = new[]
        {
            BuildProgram(mining, "KTM-2022", "Kỹ thuật khai thác mỏ K67", "B1"),
            BuildProgram(it, "CNTT-2023", "Công nghệ thông tin K68", "B1"),
            BuildProgram(geology, "KTDC-2022", "Kỹ thuật địa chất K67", "B1")
        };
        db.ChuongTrinhDaoTaos.AddRange(programs);
        await db.SaveChangesAsync(cancellationToken);

        // Các mức quy đổi dưới đây là dữ liệu demo, nhà trường có thể điều chỉnh theo quy định hiện hành.
        var rules = programs.SelectMany(program => new[]
        {
            new LanguageStandardRule { ChuongTrinhDaoTaoId = program.Id, ExamType = "VSTEP", MinimumLevel = "B1" },
            new LanguageStandardRule { ChuongTrinhDaoTaoId = program.Id, ExamType = "TOEIC", MinimumScore = 450 },
            new LanguageStandardRule { ChuongTrinhDaoTaoId = program.Id, ExamType = "IELTS", MinimumScore = 4.0m },
            new LanguageStandardRule { ChuongTrinhDaoTaoId = program.Id, ExamType = "TOEFL", MinimumScore = 450 },
            new LanguageStandardRule { ChuongTrinhDaoTaoId = program.Id, ExamType = "HSK", MinimumLevel = "4" }
        });
        db.LanguageStandardRules.AddRange(rules);

        var students = new[]
        {
            new SinhVien { MaSinhVien = "2221050001", HoTen = "Nguyễn Minh Anh", Email = "minhanh@example.edu.vn", AcademicCohort = cohort67, ChuongTrinhDaoTao = programs[0] },
            new SinhVien { MaSinhVien = "2221050002", HoTen = "Trần Quốc Bảo", Email = "quocbao@example.edu.vn", AcademicCohort = cohort67, ChuongTrinhDaoTao = programs[0] },
            new SinhVien { MaSinhVien = "2321050003", HoTen = "Lê Thu Hà", Email = "thuha@example.edu.vn", AcademicCohort = cohort68, ChuongTrinhDaoTao = programs[1] },
            new SinhVien { MaSinhVien = "2221050004", HoTen = "Phạm Đức Long", Email = "duclong@example.edu.vn", AcademicCohort = cohort67, ChuongTrinhDaoTao = programs[2] },
            new SinhVien { MaSinhVien = "2321050005", HoTen = "Đỗ Ngọc Mai", Email = "ngocmai@example.edu.vn", AcademicCohort = cohort68, ChuongTrinhDaoTao = programs[1] }
        };
        db.SinhViens.AddRange(students);
        await db.SaveChangesAsync(cancellationToken);

        db.KetQuaNgoaiNgus.AddRange(
            new KetQuaNgoaiNgu { SinhVienId = students[0].Id, ExamType = "VSTEP", Level = "B1", IssueDate = new DateTime(2025, 6, 15), ExamCode = "VSTEP-HUMG-0001", VerificationStatus = VerificationStatus.Approved },
            new KetQuaNgoaiNgu { SinhVienId = students[1].Id, ExamType = "TOEIC", Score = 420, IssueDate = new DateTime(2025, 8, 3), ExamCode = "TOEIC-HUMG-0002", VerificationStatus = VerificationStatus.Approved },
            new KetQuaNgoaiNgu { SinhVienId = students[2].Id, ExamType = "IELTS", Score = 5.5m, IssueDate = new DateTime(2025, 9, 20), ExamCode = "IELTS-HUMG-0003", VerificationStatus = VerificationStatus.Pending },
            new KetQuaNgoaiNgu { SinhVienId = students[3].Id, ExamType = "VSTEP", Level = "A2", IssueDate = new DateTime(2025, 4, 12), ExamCode = "VSTEP-HUMG-0004", VerificationStatus = VerificationStatus.Approved });
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ChuongTrinhDaoTao BuildProgram(KhoaNganh major, string code, string name, string requiredLevel) =>
        new()
        {
            KhoaNganh = major,
            Code = code,
            Name = name,
            RequiredLevel = requiredLevel,
            RequiredScore = null
        };

    private async Task SeedAdministratorAsync()
    {
        var email = configuration["AdminSeed:Email"];
        var password = configuration["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Chưa cấu hình AdminSeed:Email/Password trong user-secrets; bỏ qua tạo tài khoản Administrator.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Quản trị viên hệ thống"
            };
            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể tạo tài khoản Administrator: {string.Join("; ", createResult.Errors.Select(x => x.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Administrator"))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Administrator");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không thể gán vai trò Administrator: {string.Join("; ", roleResult.Errors.Select(x => x.Description))}");
            }
        }
    }

    private async Task SeedStaffPermissionsAsync(CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByNameAsync("Staff");
        if (role is null)
        {
            return;
        }

        var controllerNames = new[] { "Majors", "Students", "Scores", "Imports" };
        foreach (var controller in controllerNames)
        {
            var exists = await db.Permissions.AnyAsync(
                x => x.RoleId == role.Id && x.Controller == controller && x.Action == "*",
                cancellationToken);
            if (!exists)
            {
                db.Permissions.Add(new Permission
                {
                    RoleId = role.Id,
                    Controller = controller,
                    Action = "*",
                    IsEnabled = true
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
