using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class SinhVienCodeSequence
{
    [Range(2000, 2099)]
    public int NamNhapHoc { get; set; }

    [StringLength(2, MinimumLength = 2)]
    [RegularExpression(@"^\d{2}$")]
    public string MaHeDaoTao { get; set; } = string.Empty;

    [StringLength(2, MinimumLength = 2)]
    [RegularExpression(@"^\d{2}$")]
    public string MaNganh { get; set; } = string.Empty;

    [Range(0, 9999)]
    public int SoThuTuCuoi { get; set; }
}
