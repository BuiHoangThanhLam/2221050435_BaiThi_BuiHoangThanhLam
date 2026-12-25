using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.Entities;

public sealed class AcademicCohort
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(2000, 2100)]
    public int StartYear { get; set; }

    public ICollection<SinhVien> Students { get; set; } = new List<SinhVien>();
}
