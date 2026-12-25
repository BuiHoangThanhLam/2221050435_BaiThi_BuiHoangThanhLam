using BaiThi2512.Authorization;
using BaiThi2512.Data;
using BaiThi2512.Models.Entities;
using BaiThi2512.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Controllers;

[CustomAuthorize]
public sealed class MajorsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View();
    }

    public async Task<IActionResult> Table(string? q, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.ChuongTrinhDaoTaos.Include(x => x.KhoaNganh)
            .Include(x => x.StandardRules).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(x => x.Code.Contains(q) || x.Name.Contains(q) ||
                                     x.KhoaNganh!.Name.Contains(q));
        }

        var totalCount = await query.CountAsync();
        var items = await query.OrderBy(x => x.KhoaNganh!.Name).ThenBy(x => x.Code)
            .Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync();
        return PartialView("_Table", new PagedResult<ChuongTrinhDaoTao>(items, pageIndex, pageSize, totalCount));
    }

    public async Task<IActionResult> MajorTable(string? q, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.KhoaNganhs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(x => x.Code.Contains(q) || x.Name.Contains(q) || x.FacultyName.Contains(q));
        }

        var totalCount = await query.CountAsync();
        var items = await query.OrderBy(x => x.Code).Skip((pageIndex - 1) * pageSize)
            .Take(pageSize).ToListAsync();
        return PartialView("_MajorTable", new PagedResult<KhoaNganh>(items, pageIndex, pageSize, totalCount));
    }

    public async Task<IActionResult> MajorForm(int? id)
    {
        var model = id.HasValue
            ? await db.KhoaNganhs.Where(x => x.Id == id.Value).Select(x => new MajorFormViewModel
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                FacultyName = x.FacultyName
            }).FirstOrDefaultAsync()
            : new MajorFormViewModel();
        return model is null ? NotFound() : PartialView("_MajorFormModal", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMajor(MajorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError();
        }
        if (await db.KhoaNganhs.AnyAsync(x => x.Code == model.Code && x.Id != model.Id))
        {
            return Json(new { success = false, message = "Mã ngành đã tồn tại." });
        }

        var entity = model.Id == 0 ? new KhoaNganh() : await db.KhoaNganhs.FindAsync(model.Id);
        if (entity is null)
        {
            return Json(new { success = false, message = "Không tìm thấy ngành đào tạo." });
        }

        entity.Code = model.Code.Trim();
        entity.Name = model.Name.Trim();
        entity.FacultyName = model.FacultyName.Trim();
        if (model.Id == 0)
        {
            db.KhoaNganhs.Add(entity);
        }

        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã lưu ngành đào tạo." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMajor(int id)
    {
        var major = await db.KhoaNganhs.FindAsync(id);
        if (major is null)
        {
            return Json(new { success = false, message = "Không tìm thấy ngành đào tạo." });
        }
        if (await db.ChuongTrinhDaoTaos.AnyAsync(x => x.KhoaNganhId == id))
        {
            return Json(new { success = false, message = "Không thể xóa ngành đang được chương trình đào tạo sử dụng." });
        }

        db.KhoaNganhs.Remove(major);
        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã xóa ngành đào tạo." });
    }

    public async Task<IActionResult> Form(int? id, int? ruleId)
    {
        ProgramFormViewModel model;
        if (id.HasValue)
        {
            var program = await db.ChuongTrinhDaoTaos.Include(x => x.StandardRules)
                .FirstOrDefaultAsync(x => x.Id == id.Value);
            if (program is null)
            {
                return NotFound();
            }

            var rule = ruleId is > 0
                ? program.StandardRules.FirstOrDefault(x => x.Id == ruleId.Value)
                : program.StandardRules.OrderBy(x => x.Id).FirstOrDefault();
            if (ruleId is > 0 && rule is null)
            {
                return NotFound();
            }
            if (ruleId == 0)
            {
                rule = null;
            }

            model = new ProgramFormViewModel
            {
                Id = program.Id,
                StandardRuleId = rule?.Id ?? 0,
                KhoaNganhId = program.KhoaNganhId,
                Code = program.Code,
                Name = program.Name,
                RequiredLevel = program.RequiredLevel,
                RequiredScore = program.RequiredScore,
                ExamType = rule?.ExamType ?? string.Empty,
                MinimumScore = rule?.MinimumScore,
                MinimumLevel = rule?.MinimumLevel
            };
            model.RuleOptions = new[] { new SelectListItem("+ Thêm ngưỡng quy đổi", "0") }
                .Concat(program.StandardRules.OrderBy(x => x.ExamType)
                    .Select(x => new SelectListItem(x.ExamType, x.Id.ToString(), x.Id == model.StandardRuleId)))
                .ToList();
        }
        else
        {
            model = new ProgramFormViewModel();
            model.RuleOptions = [new SelectListItem("+ Thêm ngưỡng quy đổi", "0", true)];
        }

        await PopulateMajorsAsync(model);
        return PartialView("_FormModal", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ProgramFormViewModel model)
    {
        if (!model.MinimumScore.HasValue && string.IsNullOrWhiteSpace(model.MinimumLevel))
        {
            ModelState.AddModelError(nameof(model.MinimumLevel), "Cần nhập ngưỡng điểm hoặc cấp độ quy đổi.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationError();
        }
        if (!await db.KhoaNganhs.AnyAsync(x => x.Id == model.KhoaNganhId))
        {
            return Json(new { success = false, message = "Ngành đào tạo đã chọn không tồn tại." });
        }

        var duplicate = await db.ChuongTrinhDaoTaos.AnyAsync(x => x.Code == model.Code && x.Id != model.Id);
        if (duplicate)
        {
            return Json(new { success = false, message = "Mã chương trình đào tạo đã tồn tại." });
        }

        var entity = model.Id == 0
            ? new ChuongTrinhDaoTao()
            : await db.ChuongTrinhDaoTaos.Include(x => x.StandardRules).FirstOrDefaultAsync(x => x.Id == model.Id);
        if (entity is null)
        {
            return Json(new { success = false, message = "Không tìm thấy chương trình đào tạo." });
        }

        entity.KhoaNganhId = model.KhoaNganhId;
        entity.Code = model.Code.Trim();
        entity.Name = model.Name.Trim();
        entity.RequiredLevel = model.RequiredLevel.Trim();
        entity.RequiredScore = model.RequiredScore;

        var rule = model.StandardRuleId > 0
            ? entity.StandardRules.FirstOrDefault(x => x.Id == model.StandardRuleId)
            : entity.StandardRules.FirstOrDefault(
                x => string.Equals(x.ExamType, model.ExamType, StringComparison.OrdinalIgnoreCase));
        if (model.StandardRuleId > 0 && rule is null)
        {
            return Json(new { success = false, message = "Ngưỡng quy đổi đã chọn không thuộc chương trình này." });
        }
        if (entity.StandardRules.Any(x => x.Id != model.StandardRuleId &&
                                          string.Equals(x.ExamType, model.ExamType, StringComparison.OrdinalIgnoreCase)))
        {
            return Json(new { success = false, message = "Loại chứng chỉ đã có ngưỡng quy đổi trong chương trình này." });
        }
        if (rule is null)
        {
            rule = new LanguageStandardRule { ExamType = model.ExamType.Trim() };
            entity.StandardRules.Add(rule);
        }

        rule.ExamType = model.ExamType.Trim();
        rule.MinimumScore = model.MinimumScore;
        rule.MinimumLevel = model.MinimumLevel?.Trim();

        if (model.Id == 0)
        {
            db.ChuongTrinhDaoTaos.Add(entity);
        }

        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã lưu chương trình và chuẩn đầu ra." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var program = await db.ChuongTrinhDaoTaos.FindAsync(id);
        if (program is null)
        {
            return Json(new { success = false, message = "Không tìm thấy chương trình đào tạo." });
        }

        if (await db.SinhViens.AnyAsync(x => x.ChuongTrinhDaoTaoId == id))
        {
            return Json(new { success = false, message = "Không thể xóa chương trình đang có sinh viên." });
        }

        db.ChuongTrinhDaoTaos.Remove(program);
        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã xóa chương trình đào tạo." });
    }

    private async Task PopulateMajorsAsync(ProgramFormViewModel model)
    {
        model.Majors = await db.KhoaNganhs.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new SelectListItem(x.Name, x.Id.ToString(), x.Id == model.KhoaNganhId))
            .ToListAsync();
    }

    private JsonResult ValidationError()
    {
        var errors = ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).ToArray();
        return Json(new { success = false, message = string.Join(" ", errors) });
    }
}
