using System;
using System.Collections.Generic;

namespace Challenges.Models;

public partial class User
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public int? Age { get; set; }

    public DateTime? CreatedAt { get; set; }

    public string Password { get; set; } = null!;

    public string? Role { get; set; }

    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
