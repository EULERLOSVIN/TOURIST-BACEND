using System;
using System.Collections.Generic;

namespace Persistence;

public partial class ActivityAbailable
{
    public int IdActivityAbailable { get; set; }

    public string Name { get; set; } = null!;

    public int IdPlace { get; set; }

    public virtual Place IdPlaceNavigation { get; set; } = null!;
}
