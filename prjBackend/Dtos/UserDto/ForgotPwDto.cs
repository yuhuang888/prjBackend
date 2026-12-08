using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.UserDto
{
    public class ForgotPwDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";
    }
}
