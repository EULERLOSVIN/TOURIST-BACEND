using System;
using System.Collections.Generic;

namespace Persistence;

public partial class ItineraryDay
{
    public int IdItineraryDay { get; set; }

    public int DayNumber { get; set; }

    public DateOnly Date { get; set; }

    public string? LodgingName { get; set; }

    public string? BreakfastPlace { get; set; }

    public string? LunchPlace { get; set; }

    public string? DinnerPlace { get; set; }

    public int IdItinerary { get; set; }

    public virtual Itinerary IdItineraryNavigation { get; set; } = null!;

    public virtual ICollection<ItineraryItem> ItineraryItems { get; set; } = new List<ItineraryItem>();
}
