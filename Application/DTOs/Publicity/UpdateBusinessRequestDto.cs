using System;
using System.Collections.Generic;
using System.Text;

namespace Application.DTOs.Publicity
{
    public class UpdateBusinessRequestDto
    {
        public int IdBusiness { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public string? ImageBase64 { get; set; }
        public string? Address { get; set; }
        public string WhatsappNumber { get; set; } = string.Empty;
        public bool State { get; set; }
        public string? LinkGoogleMaps { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public decimal MonthlyFee { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int IdBusinessCategory { get; set; }
        public List<int>? PlaceIds { get; set; }
    }
}
