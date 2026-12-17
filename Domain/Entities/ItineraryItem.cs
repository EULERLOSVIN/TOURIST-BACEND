using System;
using System.Collections.Generic;

namespace Persistence;

public partial class ItineraryItem
{
    public int IdItineraryItem { get; set; }

    public int ItemOrder { get; set; }

    public TimeOnly? StartTime { get; set; }

    public TimeOnly? EndTime { get; set; }

    public int IdItineraryDay { get; set; }

    public int IdItinerary { get; set; }

    public int IdPlace { get; set; }

    public virtual ItineraryDay IdItineraryDayNavigation { get; set; } = null!;

    public virtual Itinerary IdItineraryNavigation { get; set; } = null!;

    public virtual Place IdPlaceNavigation { get; set; } = null!;
}
