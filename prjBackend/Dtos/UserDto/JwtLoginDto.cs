namespace prjBackend.Dtos.UserDto;

public sealed class JwtLoginDto : LoginDto
{
    public string CaptchaToken { get; set; } = "";
}
