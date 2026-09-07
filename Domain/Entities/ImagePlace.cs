using System;
using System.Collections.Generic;

namespace Persistence;

public partial class ImagePlace
{
    public int IdImagePlace { get; set; }

    public string UrlImage { get; set; } = null!;

    public bool IsMain { get; set; }

    public int IdPlace { get; set; }

    public virtual Place IdPlaceNavigation { get; set; } = null!;
}
