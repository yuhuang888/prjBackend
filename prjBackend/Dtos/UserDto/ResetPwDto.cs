using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.UserDto
{
    public class ResetPwDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        public string NewPassword { get; set; } = "";

        [Required]
        public string ConfirmPassword { get; set; } = "";
    }
}
