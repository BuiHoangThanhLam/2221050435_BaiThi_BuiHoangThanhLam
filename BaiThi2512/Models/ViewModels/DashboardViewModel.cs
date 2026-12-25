namespace BaiThi2512.Models.ViewModels;

public sealed class DashboardViewModel
{
    public int StudentCount { get; init; }
    public int PassedCount { get; init; }
    public int NotPassedCount { get; init; }
    public int PendingCount { get; init; }
    public IReadOnlyList<GraduationStatusRow> RecentStudents { get; init; } = [];
}

public sealed record GraduationStatusRow(
    int StudentId,
    string StudentCode,
    string StudentName,
    string ProgramName,
    string Status,
    string BadgeClass);

public sealed record ScoreListRow(
    int Id,
    string StudentCode,
    string StudentName,
    string ExamType,
    decimal? Score,
    string? Level,
    DateTime IssueDate,
    string ExamCode,
    string VerificationStatus,
    string GraduationStatus);
