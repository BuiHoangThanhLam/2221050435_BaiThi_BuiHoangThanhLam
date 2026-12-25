using BaiThi2512.Data;
using BaiThi2512.Models.Entities;
using BaiThi2512.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Services;

public sealed class GraduationStandardService(ApplicationDbContext db)
{
    private static readonly IReadOnlyDictionary<string, int> LevelRanks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        ["A1"] = 1, ["A2"] = 2, ["B1"] = 3, ["B2"] = 4, ["C1"] = 5, ["C2"] = 6,
        ["3"] = 3, ["4"] = 4, ["5"] = 5, ["6"] = 6
    };

    public async Task<Dictionary<int, GraduationStatusRow>> GetStatusesAsync(
        IEnumerable<SinhVien> students,
        CancellationToken cancellationToken = default)
    {
        var studentList = students.ToList();
        var studentIds = studentList.Select(x => x.Id).ToArray();
        var programIds = studentList.Select(x => x.ChuongTrinhDaoTaoId).Distinct().ToArray();

        var rules = await db.LanguageStandardRules
            .Where(x => programIds.Contains(x.ChuongTrinhDaoTaoId))
            .ToListAsync(cancellationToken);
        var approvedResults = await db.KetQuaNgoaiNgus
            .Where(x => studentIds.Contains(x.SinhVienId) && x.VerificationStatus == VerificationStatus.Approved)
            .ToListAsync(cancellationToken);
        var pendingStudentIds = await db.KetQuaNgoaiNgus
            .Where(x => studentIds.Contains(x.SinhVienId) && x.VerificationStatus == VerificationStatus.Pending)
            .Select(x => x.SinhVienId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return studentList.ToDictionary(
            student => student.Id,
            student =>
            {
                var passed = approvedResults.Any(result =>
                    result.SinhVienId == student.Id &&
                    rules.Any(rule => rule.ChuongTrinhDaoTaoId == student.ChuongTrinhDaoTaoId &&
                                      string.Equals(rule.ExamType, result.ExamType, StringComparison.OrdinalIgnoreCase) &&
                                      MeetsStandard(result, rule)));
                var pending = pendingStudentIds.Contains(student.Id);
                var (status, badgeClass) = passed
                    ? ("Đạt chuẩn", "text-bg-success")
                    : pending ? ("Chờ duyệt", "text-bg-warning") : ("Chưa đạt chuẩn", "text-bg-secondary");

                return new GraduationStatusRow(
                    student.Id,
                    student.MaSinhVien,
                    student.HoTen,
                    student.ChuongTrinhDaoTao?.Name ?? string.Empty,
                    status,
                    badgeClass);
            });
    }

    public static bool MeetsStandard(KetQuaNgoaiNgu result, LanguageStandardRule rule)
    {
        var hasCriterion = false;
        if (rule.MinimumScore.HasValue)
        {
            hasCriterion = true;
            if (!result.Score.HasValue || result.Score.Value < rule.MinimumScore.Value)
            {
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(rule.MinimumLevel))
        {
            hasCriterion = true;
            if (string.IsNullOrWhiteSpace(result.Level) ||
                !LevelRanks.TryGetValue(rule.MinimumLevel, out var requiredRank) ||
                !LevelRanks.TryGetValue(result.Level, out var achievedRank) ||
                achievedRank < requiredRank)
            {
                return false;
            }
        }

        return hasCriterion;
    }
}
