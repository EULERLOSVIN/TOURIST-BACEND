using Application.DTOs.Authentication;

namespace Application.DTOs.Publicity
{
    public class PublicityInitialDataDto
    {
        public List<BusinessCategoryLookupDto> Categories { get; set; } = new();
        public PublicityAnalyticsDto Analytics { get; set; } = new();
        public PagedResultDto<BusinessDto> Businesses { get; set; } = new();
    }
}