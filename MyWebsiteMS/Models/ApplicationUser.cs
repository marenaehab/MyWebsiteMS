using Microsoft.AspNetCore.Identity;

namespace MyWebsiteMS.Models;

// IdentityUser already has Email, PasswordHash, etc. We only add the name.
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
