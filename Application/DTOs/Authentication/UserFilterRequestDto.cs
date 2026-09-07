namespace Application.DTOs.Authentication
{
    public class UserFilterRequestDto
    {
        public string? SearchTerm { get; set; } // Para buscar por nombre, correo o DNI
        public int? IdRole { get; set; }
        public int? IdAccountState { get; set; }
        public int PageNumber { get; set; } = 1; // Página inicial por defecto
        public int PageSize { get; set; } = 15;  // Tu requerimiento de 15 por defecto
    }
}