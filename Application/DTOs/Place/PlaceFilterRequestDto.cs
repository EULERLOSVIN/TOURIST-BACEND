namespace Application.DTOs.Places
{
    // Objeto que captura la petición de la UI de Angular con filtros opcionales
    public class PlaceFilterRequestDto
    {
        public string? SearchTerm { get; set; }
        public int? IdCategoryOfPlace { get; set; }
        public string? DestinationState { get; set; } // "Abierto al Público" o "Cerrado Temporalmente"
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    // Modelo de salida completo con toda la información relacional mapeada
    public class PlaceDetailsDto
    {
        public int IdPlace { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Ubication { get; set; } = string.Empty;
        public string LinkGoogleMaps { get; set; } = string.Empty;
        public string BusinessHours { get; set; } = string.Empty;
        public decimal CostAdult { get; set; }
        public decimal CostChild { get; set; }
        public string DestinationState { get; set; } = string.Empty;
        public int IdCategoryOfPlace { get; set; }
        public string CategoryName { get; set; } = string.Empty;

        // Datos Completo de Tablas Hijas
        public List<string> GalleryUrls { get; set; } = new();
        public List<string> Recommendations { get; set; } = new();
        public List<string> Activities { get; set; } = new();
    }
}