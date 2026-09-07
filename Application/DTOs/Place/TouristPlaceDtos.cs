namespace Application.DTOs.Places
{
    public class TouristPlaceFilterRequestDto
    {
        public string? SearchTerm { get; set; }
        public int? IdCategoryOfPlace { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 6;
    }

    public class TouristPlaceDetailsDto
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

        public List<string> GalleryUrls { get; set; } = new();
        public List<string> Recommendations { get; set; } = new();
        public List<string> Activities { get; set; } = new();

        // 🚀 Ajustado: Lista de comentarios con la estructura real de tu BD
        public List<TouristCommentDto> Comments { get; set; } = new();
    }

    public class TouristCommentDto
    {
        public int IdComment { get; set; }
        public string NameUser { get; set; } = string.Empty;
        public int Qualification { get; set; }
        public string CommentText { get; set; } = string.Empty;
    }
}