namespace Application.DTOs.Authentication
{
    public class UserDetailsDto
    {
        public int IdAccount { get; set; }
        public string Dni { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime RegistrationDate { get; set; }
        public int IdRole { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public int IdAccountState { get; set; }
        public string StateName { get; set; } = string.Empty;
    }
}