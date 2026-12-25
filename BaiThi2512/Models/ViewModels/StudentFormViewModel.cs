using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BaiThi2512.Models.ViewModels;

public sealed class StudentFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(24)]
    public string MaSinhVien { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string HoTen { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khóa học.")]
    public int AcademicCohortId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn chương trình đào tạo.")]
    public int ChuongTrinhDaoTaoId { get; set; }

    public IEnumerable<SelectListItem> Cohorts { get; set; } = [];
    public IEnumerable<SelectListItem> Programs { get; set; } = [];
}
