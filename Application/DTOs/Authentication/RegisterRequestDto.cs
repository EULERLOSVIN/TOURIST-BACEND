namespace Application.DTOs.Authentication
{
    public class RegisterRequestDto
    {
        public string Dni { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int IdRole { get; set; }
        public int IdAccountState { get; set; }
    }
}