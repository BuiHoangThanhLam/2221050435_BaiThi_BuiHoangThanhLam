using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BaiThi2512.Models.Entities;

public sealed class Permission
{
    public int Id { get; set; }
    public string RoleId { get; set; } = string.Empty;
    public IdentityRole? Role { get; set; }

    [Required, StringLength(100)]
    public string Controller { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Action { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;
}
