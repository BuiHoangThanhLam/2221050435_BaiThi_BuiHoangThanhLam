using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.Entities;

public enum VerificationStatus
{
    Pending,
    Approved,
    Rejected
}

public sealed class KetQuaNgoaiNgu
{
    public int Id { get; set; }
    public int SinhVienId { get; set; }
    public SinhVien? SinhVien { get; set; }

    [Required, StringLength(32)]
    public string ExamType { get; set; } = string.Empty;

    [Range(0, 990)]
    public decimal? Score { get; set; }

    [StringLength(20)]
    public string? Level { get; set; }

    [DataType(DataType.Date)]
    public DateTime IssueDate { get; set; }

    [Required, StringLength(64)]
    public string ExamCode { get; set; } = string.Empty;

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
}
