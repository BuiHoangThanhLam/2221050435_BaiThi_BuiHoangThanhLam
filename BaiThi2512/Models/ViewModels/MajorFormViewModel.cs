using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.ViewModels;

public sealed class MajorFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [StringLength(160)]
    public string FacultyName { get; set; } = string.Empty;
}
