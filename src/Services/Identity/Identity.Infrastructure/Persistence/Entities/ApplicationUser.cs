using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Persistence.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName {get; set;} = string.Empty;

    public DateTimeOffset CreatedAt {get; set;} = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt {get; set;} = DateTimeOffset.UtcNow;
}