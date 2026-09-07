using System;
using System.Collections.Generic;

namespace Persistence;

public partial class CommentState
{
    public int IdCommentState { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
