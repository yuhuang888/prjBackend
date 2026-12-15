using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.UserDto
{
    public class ResetPwDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required, MaxLength(2048)]
        public string Token { get; set; } = "";

        [Required]
        public string NewPassword { get; set; } = "";

        [Required]
        public string ConfirmPassword { get; set; } = "";
    }
}
