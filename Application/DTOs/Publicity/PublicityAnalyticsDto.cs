using System;
using System.Collections.Generic;
using System.Text;

namespace Application.DTOs.Publicity
{
    public class PublicityAnalyticsDto
    {
        public int TotalSponsors { get; set; }
        public int ActiveCampaigns { get; set; }
        public int InactiveCampaigns { get; set; }
        public decimal MonthlyRevenueActive { get; set; }
        public List<CategoryChartItemDto> ByCategory { get; set; } = new();
    }
}
