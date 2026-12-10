using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.UserDto
{
    public class GoogleLoginDto
    {
        [Required]
        public string Credential { get; set; } = string.Empty;
    }
}
