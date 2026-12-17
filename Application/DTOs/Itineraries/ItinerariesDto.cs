namespace Application.DTOs.Itineraries
{
    public class ItineraryDetailsDto
    {
        public int IdItinerary { get; set; }
        public int IdAccount { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public DateTime CreationDate { get; set; }
        public List<ItineraryDayDto> Days { get; set; } = new();
    }

    public class ItineraryDayDto
    {
        public int IdItineraryDay { get; set; }
        public int IdItinerary { get; set; }
        public int DayNumber { get; set; }
        public DateOnly Date { get; set; }
        public string LodgingName { get; set; } = string.Empty;
        public string BreakfastPlace { get; set; } = string.Empty;
        public string LunchPlace { get; set; } = string.Empty;
        public string DinnerPlace { get; set; } = string.Empty;
        public List<ItineraryItemDto> Items { get; set; } = new();
    }

    public class ItineraryItemDto
    {
        public int IdItineraryItem { get; set; }
        public int IdItineraryDay { get; set; }
        public int IdItinerary { get; set; }
        public int IdPlace { get; set; }
        public string PlaceTitle { get; set; } = string.Empty;
        public string Ubication { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public decimal CostAdult { get; set; }
        public int ItemOrder { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
    }

    public class UpdateItineraryHeaderRequestDto
    {
        public int IdItinerary { get; set; }
        public int IdAccount { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
    }

    public class AddItineraryDayRequestDto
    {
        public int IdItinerary { get; set; }
        public int IdAccount { get; set; }
        public int DayNumber { get; set; }
        public DateOnly? Date { get; set; }
    }

    public class UpdateDayLogisticsRequestDto
    {
        public int IdItineraryDay { get; set; }
        public int IdAccount { get; set; }
        public string? LodgingName { get; set; }
        public string? BreakfastPlace { get; set; }
        public string? LunchPlace { get; set; }
        public string? DinnerPlace { get; set; }
    }

    public class ApplyLodgingAllDaysRequestDto
    {
        public int IdItinerary { get; set; }
        public int IdAccount { get; set; }
        public string? LodgingName { get; set; }
    }

    public class AddItineraryItemRequestDto
    {
        public int IdItineraryDay { get; set; }
        public int IdAccount { get; set; }
        public int IdPlace { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
    }

    public class UpdateItemScheduleRequestDto
    {
        public int IdItineraryItem { get; set; }
        public int IdAccount { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
    }

    public class ReorderItineraryItemsRequestDto
    {
        public int IdItineraryDay { get; set; }
        public int IdAccount { get; set; }
        public List<int> OrderedItemIds { get; set; } = new();
    }
}