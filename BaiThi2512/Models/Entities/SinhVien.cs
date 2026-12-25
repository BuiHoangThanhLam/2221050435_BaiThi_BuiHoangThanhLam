using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.Entities;

public sealed class SinhVien
{
    public int Id { get; set; }

    [Required, StringLength(24)]
    public string MaSinhVien { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string HoTen { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    public int AcademicCohortId { get; set; }
    public AcademicCohort? AcademicCohort { get; set; }
    public int ChuongTrinhDaoTaoId { get; set; }
    public ChuongTrinhDaoTao? ChuongTrinhDaoTao { get; set; }
    public ICollection<KetQuaNgoaiNgu> KetQuaNgoaiNgus { get; set; } = new List<KetQuaNgoaiNgu>();
}
