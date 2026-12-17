using System;
using System.Collections.Generic;

namespace Persistence;

public partial class Itinerary
{
    public int IdItinerary { get; set; }

    public string Title { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public DateTime CreationDate { get; set; }

    public int IdAccount { get; set; }

    public virtual Account IdAccountNavigation { get; set; } = null!;

    public virtual ICollection<ItineraryDay> ItineraryDays { get; set; } = new List<ItineraryDay>();

    public virtual ICollection<ItineraryItem> ItineraryItems { get; set; } = new List<ItineraryItem>();
}
