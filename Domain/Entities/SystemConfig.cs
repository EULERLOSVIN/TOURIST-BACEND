using System;
using System.Collections.Generic;

namespace Persistence;

public partial class SystemConfig
{
    public int IdSystemConfig { get; set; }

    public string TitleMain { get; set; } = null!;

    public string Subtitle { get; set; } = null!;

    public string? UrlImageMain { get; set; }

    public string? UrlLoginImage { get; set; }
}
