using System;
using System.Collections.Generic;

namespace Persistence;

public partial class Account
{
    public int IdAccount { get; set; }

    public string Dni { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public DateTime RegistrationDate { get; set; }

    public int IdRole { get; set; }

    public int IdAccountState { get; set; }

    public virtual AccountState IdAccountStateNavigation { get; set; } = null!;

    public virtual Role IdRoleNavigation { get; set; } = null!;

    public virtual ICollection<Itinerary> Itineraries { get; set; } = new List<Itinerary>();
}
