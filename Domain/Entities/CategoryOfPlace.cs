using System;
using System.Collections.Generic;

namespace Persistence;

public partial class CategoryOfPlace
{
    public int IdCategoryOfPlace { get; set; }

    public string Name { get; set; } = null!;

    public string? Icon { get; set; }

    public virtual ICollection<Place> Places { get; set; } = new List<Place>();
}
