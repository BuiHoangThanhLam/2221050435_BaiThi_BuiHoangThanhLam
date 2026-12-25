using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BaiThi2512.Models;

namespace BaiThi2512.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class RolesController(
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await roleManager.Roles.OrderBy(x => x.Name).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Tên vai trò là bắt buộc.";
            return RedirectToAction(nameof(Index));
        }

        var result = await roleManager.CreateAsync(new IdentityRole(name.Trim()));
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] =
            result.Succeeded ? "Đã tạo vai trò." : string.Join(" ", result.Errors.Select(x => x.Description));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy vai trò.";
            return RedirectToAction(nameof(Index));
        }
        if (role.Name == "Administrator" || role.Name == "Staff" || role.Name == "Student")
        {
            TempData["ErrorMessage"] = "Không thể xóa vai trò hệ thống.";
            return RedirectToAction(nameof(Index));
        }
        var users = await userManager.Users.ToListAsync();
        var hasAssignedUsers = false;
        foreach (var user in users)
        {
            if (await userManager.IsInRoleAsync(user, role.Name!))
            {
                hasAssignedUsers = true;
                break;
            }
        }
        if (hasAssignedUsers)
        {
            TempData["ErrorMessage"] = "Không thể xóa vai trò đang được gán cho người dùng.";
            return RedirectToAction(nameof(Index));
        }

        var result = await roleManager.DeleteAsync(role);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] =
            result.Succeeded ? "Đã xóa vai trò." : string.Join(" ", result.Errors.Select(x => x.Description));
        return RedirectToAction(nameof(Index));
    }
}
