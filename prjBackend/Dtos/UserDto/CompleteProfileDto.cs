using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.UserDto;

public sealed class CompleteProfileDto
{
    [Required, MaxLength(50)]
    public string Name { get; set; } = "";

    [Required, RegularExpression(@"09[0-9]{8}", ErrorMessage = "請輸入 09 開頭的 10 碼手機號碼。")]
    public string Phone { get; set; } = "";

    [RegularExpression(@"[A-Za-z][0-9]{9}", ErrorMessage = "請輸入 1 個英文字母及 9 位數字。")]
    public string? IdentityNumber { get; set; }

    [Required, MaxLength(100)]
    public string Address { get; set; } = "";
}
