using System.ComponentModel.DataAnnotations;
using BaiThi2512.Models.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BaiThi2512.Models.ViewModels;

public sealed class ScoreFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn sinh viên.")]
    public int SinhVienId { get; set; }

    [Required, StringLength(32)]
    public string ExamType { get; set; } = "VSTEP";

    [Range(0, 990)]
    public decimal? Score { get; set; }

    [StringLength(20)]
    public string? Level { get; set; }

    [DataType(DataType.Date)]
    public DateTime IssueDate { get; set; } = DateTime.Today;

    [Required, StringLength(64)]
    public string ExamCode { get; set; } = string.Empty;

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
    public IEnumerable<SelectListItem> Students { get; set; } = [];
}
