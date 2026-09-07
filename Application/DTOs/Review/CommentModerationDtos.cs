namespace Application.DTOs.Places
{
    // 🔍 1. DTO para capturar los filtros de búsqueda en el Panel de Moderación Admin
    public class CommentFilterRequestDto
    {
        // Término enviado desde el buscador público o administrativo (Turista, Comentario o Lugar)
        public string? SearchTerm { get; set; }

        // Filtro por pestaña: "1" / "Pendiente" o "2" / "Aprobado"
        public string? State { get; set; }

        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    // 📋 2. DTO para renderizar las tarjetas en la grilla de Moderación
    public class CommentModerationDto
    {
        public int IdComment { get; set; }
        public string NameUser { get; set; } = string.Empty;
        public int Qualification { get; set; }
        public string CommentText { get; set; } = string.Empty;
        public DateTime CreationDate { get; set; }

        // Relación con el Atractivo Turístico
        public int IdPlace { get; set; }
        public string PlaceName { get; set; } = string.Empty;

        // Estado del comentario (1 = Pendiente, 2 = Aprobado)
        public int IdCommentState { get; set; }
        public string StateName { get; set; } = string.Empty;
    }

    // 🔄 3. DTO opcional si deseas cambiar masivamente el estado
    public class UpdateCommentStateRequestDto
    {
        public int IdComment { get; set; }
        public int IdCommentState { get; set; } // 1: Pendiente, 2: Aprobado
    }
}