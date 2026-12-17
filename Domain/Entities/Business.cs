using System;
using System.Collections.Generic;

namespace Persistence;

public partial class Business
{
    public int IdBusiness { get; set; }

    public string Name { get; set; } = null!;

    public string? ShortDescription { get; set; }

    public string? ImageUrl { get; set; }

    public string? Address { get; set; }

    public string WhatsappNumber { get; set; } = null!;

    public bool State { get; set; }

    public string? LinkGoogleMaps { get; set; }

    public string OwnerName { get; set; } = null!;

    public decimal MonthlyFee { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public int IdBusinessCategory { get; set; }

    public virtual ICollection<BusinessPlace> BusinessPlaces { get; set; } = new List<BusinessPlace>();

    public virtual BusinessCategory IdBusinessCategoryNavigation { get; set; } = null!;
}
