using BaiThi2512.Data;
using BaiThi2512.Models;
using BaiThi2512.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class UsersController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await userManager.Users.OrderBy(x => x.Email).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> AssignRoles(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        return View(new UserRoleViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = await roleManager.Roles.Where(x => x.Name != null).Select(x => x.Name!).ToListAsync(),
            SelectedRoles = await userManager.GetRolesAsync(user)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRoles(UserRoleViewModel model)
    {
        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return NotFound();
        }
        var availableRoles = await roleManager.Roles.Where(x => x.Name != null)
            .Select(x => x.Name!).ToListAsync();
        if (model.SelectedRoles.Except(availableRoles, StringComparer.OrdinalIgnoreCase).Any())
        {
            return BadRequest();
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Contains("Administrator") &&
            !model.SelectedRoles.Contains("Administrator", StringComparer.OrdinalIgnoreCase) &&
            (await userManager.GetUsersInRoleAsync("Administrator")).Count <= 1)
        {
            ModelState.AddModelError(string.Empty, "Không thể gỡ vai trò Administrator cuối cùng.");
        }

        if (!ModelState.IsValid)
        {
            model.Roles = availableRoles;
            return View(model);
        }

        var toRemove = currentRoles.Except(model.SelectedRoles).ToArray();
        var toAdd = model.SelectedRoles.Except(currentRoles).ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (toRemove.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removeResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty, string.Join(" ", removeResult.Errors.Select(x => x.Description)));
            }
        }
        if (toAdd.Length > 0 && ModelState.IsValid)
        {
            var addResult = await userManager.AddToRolesAsync(user, toAdd);
            if (!addResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty, string.Join(" ", addResult.Errors.Select(x => x.Description)));
            }
        }
        if (!ModelState.IsValid)
        {
            await transaction.RollbackAsync();
            model.Roles = availableRoles;
            model.SelectedRoles = await userManager.GetRolesAsync(user);
            return View(model);
        }

        // Cập nhật stamp để cookie cũ bị vô hiệu ở lần kiểm tra bảo mật tiếp theo.
        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Không thể cập nhật phiên bảo mật; thay đổi vai trò đã được hủy.");
            model.Roles = availableRoles;
            model.SelectedRoles = currentRoles;
            return View(model);
        }
        await transaction.CommitAsync();
        TempData["StatusMessage"] = "Đã cập nhật vai trò người dùng.";
        return RedirectToAction(nameof(Index));
    }
}
