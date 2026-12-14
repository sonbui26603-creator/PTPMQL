using System.ComponentModel.DataAnnotations;

namespace DemoMVC.ViewModels;

public enum ExcelImportMode
{
    Append,
    Upsert
}

public sealed class ExcelImportViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn file Excel.")]
    public IFormFile? File { get; set; }

    [Required]
    public ExcelImportMode Mode { get; set; } = ExcelImportMode.Append;

    public bool Confirmed { get; set; }

    public string? ResultMessage { get; set; }

    public IReadOnlyList<string> Errors { get; set; } = [];
}
