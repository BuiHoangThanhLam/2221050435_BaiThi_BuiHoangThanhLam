using BaiThi2512.Authorization;
using BaiThi2512.Data;
using BaiThi2512.Models.Entities;
using BaiThi2512.Models.ViewModels;
using BaiThi2512.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Controllers;

[CustomAuthorize]
public sealed class StudentsController(
    ApplicationDbContext db,
    GraduationStandardService graduationService) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Cohorts = await db.AcademicCohorts.OrderBy(x => x.StartYear).ToListAsync();
        return View();
    }

    public async Task<IActionResult> Table(string? q, int? cohortId, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.SinhViens.Include(x => x.AcademicCohort)
            .Include(x => x.ChuongTrinhDaoTao).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(x => x.MaSinhVien.Contains(q) || x.HoTen.Contains(q) || x.Email.Contains(q));
        }
        if (cohortId.HasValue)
        {
            query = query.Where(x => x.AcademicCohortId == cohortId.Value);
        }

        var totalCount = await query.CountAsync();
        var students = await query.OrderBy(x => x.MaSinhVien)
            .Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync();
        var statuses = await graduationService.GetStatusesAsync(students);
        var rows = students.Select(x => statuses[x.Id]).ToArray();
        return PartialView("_Table", new PagedResult<GraduationStatusRow>(rows, pageIndex, pageSize, totalCount));
    }

    public async Task<IActionResult> Form(int? id)
    {
        var model = id.HasValue
            ? await db.SinhViens.Where(x => x.Id == id.Value).Select(x => new StudentFormViewModel
            {
                Id = x.Id,
                MaSinhVien = x.MaSinhVien,
                HoTen = x.HoTen,
                Email = x.Email,
                AcademicCohortId = x.AcademicCohortId,
                ChuongTrinhDaoTaoId = x.ChuongTrinhDaoTaoId
            }).FirstOrDefaultAsync()
            : new StudentFormViewModel();
        if (model is null)
        {
            return NotFound();
        }

        await PopulateOptionsAsync(model);
        return PartialView("_FormModal", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(StudentFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError();
        }
        if (!await db.AcademicCohorts.AnyAsync(x => x.Id == model.AcademicCohortId) ||
            !await db.ChuongTrinhDaoTaos.AnyAsync(x => x.Id == model.ChuongTrinhDaoTaoId))
        {
            return Json(new { success = false, message = "Khóa học hoặc chương trình đào tạo đã chọn không tồn tại." });
        }
        if (await db.SinhViens.AnyAsync(x => x.MaSinhVien == model.MaSinhVien && x.Id != model.Id))
        {
            return Json(new { success = false, message = "Mã sinh viên đã tồn tại." });
        }
        if (await db.SinhViens.AnyAsync(x => x.Email == model.Email && x.Id != model.Id))
        {
            return Json(new { success = false, message = "Email sinh viên đã tồn tại." });
        }

        var entity = model.Id == 0
            ? new SinhVien()
            : await db.SinhViens.FindAsync(model.Id);
        if (entity is null)
        {
            return Json(new { success = false, message = "Không tìm thấy sinh viên." });
        }

        entity.MaSinhVien = model.MaSinhVien.Trim();
        entity.HoTen = model.HoTen.Trim();
        entity.Email = model.Email.Trim();
        entity.AcademicCohortId = model.AcademicCohortId;
        entity.ChuongTrinhDaoTaoId = model.ChuongTrinhDaoTaoId;
        if (model.Id == 0)
        {
            db.SinhViens.Add(entity);
        }

        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã lưu thông tin sinh viên." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await db.SinhViens.FindAsync(id);
        if (student is null)
        {
            return Json(new { success = false, message = "Không tìm thấy sinh viên." });
        }

        if (await db.KetQuaNgoaiNgus.AnyAsync(x => x.SinhVienId == id))
        {
            return Json(new { success = false, message = "Không thể xóa sinh viên đang có kết quả ngoại ngữ." });
        }

        db.SinhViens.Remove(student);
        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã xóa sinh viên." });
    }

    private async Task PopulateOptionsAsync(StudentFormViewModel model)
    {
        model.Cohorts = await db.AcademicCohorts.OrderBy(x => x.StartYear)
            .Select(x => new SelectListItem(x.Name, x.Id.ToString(), x.Id == model.AcademicCohortId))
            .ToListAsync();
        model.Programs = await db.ChuongTrinhDaoTaos.Include(x => x.KhoaNganh).OrderBy(x => x.Code)
            .Select(x => new SelectListItem($"{x.Code} - {x.KhoaNganh!.Name}", x.Id.ToString(), x.Id == model.ChuongTrinhDaoTaoId))
            .ToListAsync();
    }

    private JsonResult ValidationError()
    {
        var errors = ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).ToArray();
        return Json(new { success = false, message = string.Join(" ", errors) });
    }
}
