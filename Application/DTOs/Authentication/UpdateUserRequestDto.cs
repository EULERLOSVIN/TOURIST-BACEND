namespace Application.DTOs.Authentication
{
    public class UpdateUserRequestDto
    {
        public int IdAccount { get; set; }
        public string Dni { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Password { get; set; } // Opcional: Solo se actualiza si el admin la digita
        public int IdRole { get; set; }
        public int IdAccountState { get; set; }
    }
}