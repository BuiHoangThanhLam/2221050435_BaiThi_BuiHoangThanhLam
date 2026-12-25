using System.ComponentModel.DataAnnotations;

namespace BaiThi2512.Models.ViewModels;

public sealed class ImportViewModel
{
    [Required]
    public IFormFile? File { get; set; }

    [Required]
    public string Mode { get; set; } = "Append";

    public bool ConfirmOverwrite { get; set; }
}

public sealed class ImportSummaryViewModel
{
    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public List<string> Errors { get; set; } = [];
}
