using System;
using System.Collections.Generic;

namespace Persistence;

public partial class Place
{
    public int IdPlace { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Ubication { get; set; } = null!;

    public string? LinkGoogleMaps { get; set; }

    public string? BusinessHours { get; set; }

    public decimal CostAdult { get; set; }

    public decimal CostChild { get; set; }

    public string DestinationState { get; set; } = null!;

    public int IdCategoryOfPlace { get; set; }

    public virtual ICollection<ActivityAbailable> ActivityAbailables { get; set; } = new List<ActivityAbailable>();

    public virtual ICollection<BusinessPlace> BusinessPlaces { get; set; } = new List<BusinessPlace>();

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual CategoryOfPlace IdCategoryOfPlaceNavigation { get; set; } = null!;

    public virtual ICollection<ImagePlace> ImagePlaces { get; set; } = new List<ImagePlace>();

    public virtual ICollection<ItineraryItem> ItineraryItems { get; set; } = new List<ItineraryItem>();

    public virtual ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
}
