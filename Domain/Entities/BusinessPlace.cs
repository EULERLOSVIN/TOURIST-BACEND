using System;
using System.Collections.Generic;

namespace Persistence;

public partial class BusinessPlace
{
    public int IdBusinessPlace { get; set; }

    public int IdBusiness { get; set; }

    public int IdPlace { get; set; }

    public virtual Business IdBusinessNavigation { get; set; } = null!;

    public virtual Place IdPlaceNavigation { get; set; } = null!;
}
