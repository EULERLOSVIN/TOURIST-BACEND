using System;
using System.Collections.Generic;

namespace Persistence;

public partial class AccountState
{
    public int IdAccountState { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();
}
