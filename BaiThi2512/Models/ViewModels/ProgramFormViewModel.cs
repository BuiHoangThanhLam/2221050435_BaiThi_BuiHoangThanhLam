using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BaiThi2512.Models.ViewModels;

public sealed class ProgramFormViewModel
{
    public int Id { get; set; }
    public int StandardRuleId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngành đào tạo.")]
    public int KhoaNganhId { get; set; }

    [Required, StringLength(24)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string RequiredLevel { get; set; } = "B1";

    [Range(0, 990)]
    public decimal? RequiredScore { get; set; }

    [Required, StringLength(32)]
    public string ExamType { get; set; } = "VSTEP";

    [Range(0, 990)]
    public decimal? MinimumScore { get; set; }

    [StringLength(20)]
    public string? MinimumLevel { get; set; }

    public IEnumerable<SelectListItem> Majors { get; set; } = [];
    public IEnumerable<SelectListItem> RuleOptions { get; set; } = [];
}
