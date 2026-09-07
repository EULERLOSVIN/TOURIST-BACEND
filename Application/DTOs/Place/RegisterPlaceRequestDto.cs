namespace Application.DTOs.Places
{
    public class RegisterPlaceRequestDto
    {
        public string Title { get; set; } = string.Empty;       // Mapea a place.name
        public string Description { get; set; } = string.Empty; // Mapea a place.description
        public string City { get; set; } = string.Empty;        // Mapea a place.ubication
        public string GoogleMapsLink { get; set; } = string.Empty; // Mapea a place.linkGoogleMaps
        public string Schedule { get; set; } = string.Empty;    // Mapea a place.businessHours
        public decimal PriceAdult { get; set; }                 // Mapea a place.costAdult
        public decimal PriceChild { get; set; }                 // Mapea a place.costChild
        public bool StateToPublic { get; set; } = true;         // Controla place.destinationState
        public int IdCategory { get; set; }                     // Mapea a place.idCategoryOfPlace

        // Colecciones para las tablas hijas de tu diagrama
        public List<string> Gallery { get; set; } = new();         // Va a ImagePlace
        public string Recommendations { get; set; } = string.Empty; // Va a Recommendation
        public List<string> ActivitiesNames { get; set; } = new(); // Va a ActivityAbailable
    }
}