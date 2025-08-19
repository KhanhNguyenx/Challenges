using System;
using System.Collections.Generic;

namespace Challenges.DTOs;

public partial class UserDTO
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public int? Age { get; set; }
    public string? Role { get; set; }

}
public partial class CreateUserDTO
{
    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public int? Age { get; set; }

    public string? Role { get; set; }

    public string Password { get; set; } = null!;
}
public partial class LoginUserDTO
{
    public string Email { get; set; } = null!;

    public string Password { get; set; } = null!;
}
