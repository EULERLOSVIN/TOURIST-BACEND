namespace Application.DTOs.Publicity
{
    public class UpdateBusinessCategoryRequestDto
    {
        public int IdBusinessCategory { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}