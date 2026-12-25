using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.Entities;

public sealed class ChuongTrinhDaoTao
{
    public int Id { get; set; }
    public int KhoaNganhId { get; set; }
    public KhoaNganh? KhoaNganh { get; set; }

    [Required, StringLength(24)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string RequiredLevel { get; set; } = string.Empty;

    [Range(0, 990)]
    public decimal? RequiredScore { get; set; }

    public ICollection<LanguageStandardRule> StandardRules { get; set; } = new List<LanguageStandardRule>();
    public ICollection<SinhVien> Students { get; set; } = new List<SinhVien>();
}
