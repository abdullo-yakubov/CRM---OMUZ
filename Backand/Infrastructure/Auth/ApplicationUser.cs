using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Auth;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class ApplicationRole : IdentityRole<Guid> { }
