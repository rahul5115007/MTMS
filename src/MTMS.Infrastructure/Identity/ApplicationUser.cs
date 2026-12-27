
using Microsoft.AspNetCore.Identity;

namespace MTMS.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    // Prevents reuse of an authenticator TOTP time-step.
    public long? LastUsedTotpStep { get; set; }
}
