using BaiThi2512.Data;
using BaiThi2512.Models.Entities;
using BaiThi2512.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class PermissionsController(ApplicationDbContext db, RoleManager<IdentityRole> roleManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Roles = await roleManager.Roles.OrderBy(x => x.Name).ToListAsync();
        return View(await db.Permissions.Include(x => x.Role).OrderBy(x => x.Role!.Name)
            .ThenBy(x => x.Controller).ThenBy(x => x.Action).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(PermissionFormViewModel model)
    {
        if (!ModelState.IsValid || await roleManager.FindByIdAsync(model.RoleId) is null)
        {
            TempData["ErrorMessage"] = "Thông tin quyền không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var permission = model.Id == 0
            ? new Permission()
            : await db.Permissions.FindAsync(model.Id);
        if (permission is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy quyền cần cập nhật.";
            return RedirectToAction(nameof(Index));
        }

        permission.RoleId = model.RoleId;
        permission.Controller = model.Controller.Trim();
        permission.Action = model.Action.Trim();
        permission.IsEnabled = model.IsEnabled;
        if (model.Id == 0)
        {
            db.Permissions.Add(permission);
        }

        try
        {
            await db.SaveChangesAsync();
            TempData["StatusMessage"] = "Đã cập nhật quyền; thay đổi có hiệu lực ngay.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] = "Quyền này đã tồn tại cho vai trò đã chọn.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var permission = await db.Permissions.FindAsync(id);
        if (permission is not null)
        {
            db.Permissions.Remove(permission);
            await db.SaveChangesAsync();
        }
        TempData["StatusMessage"] = "Đã xóa quyền.";
        return RedirectToAction(nameof(Index));
    }
}
