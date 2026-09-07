using System;
using System.Collections.Generic;

namespace Persistence;

public partial class Recommendation
{
    public int IdRecommendation { get; set; }

    public string Text { get; set; } = null!;

    public int IdPlace { get; set; }

    public virtual Place IdPlaceNavigation { get; set; } = null!;
}
