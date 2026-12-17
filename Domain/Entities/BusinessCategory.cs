using System;
using System.Collections.Generic;

namespace Persistence;

public partial class BusinessCategory
{
    public int IdBusinessCategory { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Business> Businesses { get; set; } = new List<Business>();
}
