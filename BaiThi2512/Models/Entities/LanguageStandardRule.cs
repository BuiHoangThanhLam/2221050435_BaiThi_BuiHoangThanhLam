using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.Entities;

public sealed class LanguageStandardRule
{
    public int Id { get; set; }
    public int ChuongTrinhDaoTaoId { get; set; }
    public ChuongTrinhDaoTao? ChuongTrinhDaoTao { get; set; }

    [Required, StringLength(32)]
    public string ExamType { get; set; } = string.Empty;

    [Range(0, 990)]
    public decimal? MinimumScore { get; set; }

    [StringLength(20)]
    public string? MinimumLevel { get; set; }
}
