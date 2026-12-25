using Microsoft.AspNetCore.Identity;

namespace BaiThi2512.Models;

public sealed class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
