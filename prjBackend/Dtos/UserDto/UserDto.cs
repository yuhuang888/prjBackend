namespace prjBackend.Dtos.UserDto
{
    public class LoginDto
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
    }

    public class UserDto
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string Name { get; set; } = "";
        public string Address { get; set; } = "";
        public string IdentityNumber { get; set; } = "";
        public string? Phone { get; set; }
    }
}
