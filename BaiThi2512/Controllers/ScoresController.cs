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
public sealed class ScoresController(ApplicationDbContext db) : Controller
{
    public IActionResult Index() => View();

    public async Task<IActionResult> Table(
        string? q, VerificationStatus? status, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.KetQuaNgoaiNgus.Include(x => x.SinhVien).ThenInclude(x => x!.ChuongTrinhDaoTao)
            .AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(x => x.ExamCode.Contains(q) || x.ExamType.Contains(q) ||
                                     x.SinhVien!.MaSinhVien.Contains(q) || x.SinhVien.HoTen.Contains(q));
        }
        if (status.HasValue)
        {
            query = query.Where(x => x.VerificationStatus == status.Value);
        }

        var totalCount = await query.CountAsync();
        var results = await query.OrderByDescending(x => x.IssueDate)
            .Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync();
        var programIds = results.Select(x => x.SinhVien!.ChuongTrinhDaoTaoId).Distinct().ToArray();
        var rules = await db.LanguageStandardRules.Where(x => programIds.Contains(x.ChuongTrinhDaoTaoId))
            .ToListAsync();
        var rows = results.Select(result =>
        {
            var rule = rules.FirstOrDefault(x =>
                x.ChuongTrinhDaoTaoId == result.SinhVien!.ChuongTrinhDaoTaoId &&
                string.Equals(x.ExamType, result.ExamType, StringComparison.OrdinalIgnoreCase));
            var graduationStatus = result.VerificationStatus switch
            {
                VerificationStatus.Pending => "Chờ duyệt",
                VerificationStatus.Rejected => "Chưa đạt chuẩn",
                _ => rule is not null && GraduationStandardService.MeetsStandard(result, rule)
                    ? "Đạt chuẩn" : "Chưa đạt chuẩn"
            };
            return new ScoreListRow(
                result.Id, result.SinhVien!.MaSinhVien, result.SinhVien.HoTen, result.ExamType,
                result.Score, result.Level, result.IssueDate, result.ExamCode,
                result.VerificationStatus.ToString(), graduationStatus);
        }).ToArray();

        return PartialView("_Table", new PagedResult<ScoreListRow>(rows, pageIndex, pageSize, totalCount));
    }

    public async Task<IActionResult> Form(int? id)
    {
        var model = id.HasValue
            ? await db.KetQuaNgoaiNgus.Where(x => x.Id == id.Value).Select(x => new ScoreFormViewModel
            {
                Id = x.Id,
                SinhVienId = x.SinhVienId,
                ExamType = x.ExamType,
                Score = x.Score,
                Level = x.Level,
                IssueDate = x.IssueDate,
                ExamCode = x.ExamCode,
                VerificationStatus = x.VerificationStatus
            }).FirstOrDefaultAsync()
            : new ScoreFormViewModel();
        if (model is null)
        {
            return NotFound();
        }

        await PopulateStudentsAsync(model);
        return PartialView("_FormModal", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ScoreFormViewModel model)
    {
        if (!model.Score.HasValue && string.IsNullOrWhiteSpace(model.Level))
        {
            ModelState.AddModelError(nameof(model.Level), "Cần nhập điểm hoặc cấp độ chứng chỉ.");
        }
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage);
            return Json(new { success = false, message = string.Join(" ", errors) });
        }
        if (!await db.SinhViens.AnyAsync(x => x.Id == model.SinhVienId))
        {
            return Json(new { success = false, message = "Sinh viên đã chọn không tồn tại." });
        }
        if (await db.KetQuaNgoaiNgus.AnyAsync(x => x.ExamCode == model.ExamCode && x.Id != model.Id))
        {
            return Json(new { success = false, message = "Mã chứng chỉ/kỳ thi đã tồn tại." });
        }

        var entity = model.Id == 0
            ? new KetQuaNgoaiNgu()
            : await db.KetQuaNgoaiNgus.FindAsync(model.Id);
        if (entity is null)
        {
            return Json(new { success = false, message = "Không tìm thấy kết quả ngoại ngữ." });
        }

        entity.SinhVienId = model.SinhVienId;
        entity.ExamType = model.ExamType.Trim().ToUpperInvariant();
        entity.Score = model.Score;
        entity.Level = model.Level?.Trim().ToUpperInvariant();
        entity.IssueDate = model.IssueDate.Date;
        entity.ExamCode = model.ExamCode.Trim();
        entity.VerificationStatus = model.VerificationStatus;
        if (model.Id == 0)
        {
            db.KetQuaNgoaiNgus.Add(entity);
        }

        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã lưu kết quả ngoại ngữ." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await db.KetQuaNgoaiNgus.FindAsync(id);
        if (result is null)
        {
            return Json(new { success = false, message = "Không tìm thấy kết quả ngoại ngữ." });
        }

        db.KetQuaNgoaiNgus.Remove(result);
        await db.SaveChangesAsync();
        return Json(new { success = true, message = "Đã xóa kết quả ngoại ngữ." });
    }

    private async Task PopulateStudentsAsync(ScoreFormViewModel model)
    {
        model.Students = await db.SinhViens.OrderBy(x => x.MaSinhVien)
            .Select(x => new SelectListItem($"{x.MaSinhVien} - {x.HoTen}", x.Id.ToString(), x.Id == model.SinhVienId))
            .ToListAsync();
    }
}
