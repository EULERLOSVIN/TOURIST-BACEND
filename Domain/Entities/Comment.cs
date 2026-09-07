using System;
using System.Collections.Generic;

namespace Persistence;

public partial class Comment
{
    public int IdComment { get; set; }

    public string NameUser { get; set; } = null!;

    public int Qualification { get; set; }

    public string Comment1 { get; set; } = null!;

    public DateTime CreationDate { get; set; }

    public int IdPlace { get; set; }

    public int IdCommentState { get; set; }

    public virtual CommentState IdCommentStateNavigation { get; set; } = null!;

    public virtual Place IdPlaceNavigation { get; set; } = null!;
}
