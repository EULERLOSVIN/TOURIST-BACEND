namespace Application.DTOs.Places
{
    public class UpdatePlaceRequestDto
    {
        public int IdPlace { get; set; } // 👈 Llave primaria obligatoria para saber qué registro actualizar
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string GoogleMapsLink { get; set; } = string.Empty;
        public string Schedule { get; set; } = string.Empty;
        public decimal PriceAdult { get; set; }
        public decimal PriceChild { get; set; }
        public bool StateToPublic { get; set; } = true;
        public int IdCategory { get; set; }

        // Colecciones actualizadas desde la interfaz gráfica de Angular
        public List<string> Gallery { get; set; } = new();
        public string Recommendations { get; set; } = string.Empty;
        public List<string> ActivitiesNames { get; set; } = new();
    }
}