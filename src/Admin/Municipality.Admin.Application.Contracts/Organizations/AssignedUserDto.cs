using System;
using Municipality.Organizations;

namespace Municipality.Admin.Organizations;

public class AssignedUserDto
{
    public Guid UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string? Email { get; set; }

    public DateTime AssignedAt { get; set; }
}
