using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.Entities;

public sealed class KhoaNganh
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [StringLength(160)]
    public string FacultyName { get; set; } = string.Empty;

    public ICollection<ChuongTrinhDaoTao> Programs { get; set; } = new List<ChuongTrinhDaoTao>();
}
