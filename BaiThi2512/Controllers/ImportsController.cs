using BaiThi2512.Authorization;
using BaiThi2512.Data;
using BaiThi2512.Models.Entities;
using BaiThi2512.Models.ViewModels;
using ClosedXML.Excel;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Controllers;

[CustomAuthorize]
public sealed class ImportsController(
    ApplicationDbContext db,
    ILogger<ImportsController> logger) : Controller
{
    private const long MaximumUploadBytes = 10 * 1024 * 1024;
    private static readonly string[] SheetNames =
        ["KhoaNganh", "ChuongTrinh", "KhoaHoc", "SinhVien", "KetQua"];

    public IActionResult Index() => View(new ImportViewModel());

    [HttpGet]
    public IActionResult Template()
    {
        using var workbook = new XLWorkbook();
        AddSheet(workbook, "KhoaNganh", "MaNganh", "TenNganh", "TenKhoa");
        AddSheet(workbook, "ChuongTrinh", "MaChuongTrinh", "MaNganh", "TenChuongTrinh",
            "ChuanDauRa", "DiemChuan", "LoaiChungChi", "DiemQuyDoiToiThieu", "CapDoQuyDoiToiThieu");
        AddSheet(workbook, "KhoaHoc", "MaKhoa", "TenKhoaHoc", "NamBatDau");
        AddSheet(workbook, "SinhVien", "MaSinhVien", "HoTen", "Email", "MaKhoaHoc", "MaChuongTrinh");
        AddSheet(workbook, "KetQua", "MaSinhVien", "LoaiChungChi", "Diem", "CapDo",
            "NgayCap(yyyy-MM-dd)", "MaChungChi", "TrangThai(Pending/Approved/Rejected)");
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Mau-du-lieu-HUMG.xlsx");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumUploadBytes)]
    public async Task<IActionResult> Import(ImportViewModel model, CancellationToken cancellationToken)
    {
        var summary = new ImportSummaryViewModel();
        if (model.File is null || model.File.Length == 0)
        {
            ModelState.AddModelError(nameof(model.File), "Vui lòng chọn tệp Excel.");
        }
        else if (model.File.Length > MaximumUploadBytes)
        {
            ModelState.AddModelError(nameof(model.File), "Tệp nhập tối đa 10 MB.");
        }
        else if (!string.Equals(Path.GetExtension(model.File.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.File), "Chỉ chấp nhận tệp .xlsx.");
        }
        if (model.Mode is not ("Append" or "Overwrite"))
        {
            ModelState.AddModelError(nameof(model.Mode), "Chế độ nhập không hợp lệ.");
        }
        if (model.Mode == "Overwrite" && !model.ConfirmOverwrite)
        {
            ModelState.AddModelError(nameof(model.ConfirmOverwrite), "Cần xác nhận trước khi ghi đè dữ liệu nghiệp vụ.");
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).ToList();
            return View("Index", model);
        }

        try
        {
            using var stream = new MemoryStream();
            await model.File!.CopyToAsync(stream, cancellationToken);
            stream.Position = 0;
            using var workbook = new XLWorkbook(stream);
            var missingSheets = SheetNames.Where(x => !workbook.Worksheets.Contains(x)).ToArray();
            if (missingSheets.Length > 0)
            {
                summary.Errors.Add($"Thiếu worksheet: {string.Join(", ", missingSheets)}.");
                ViewBag.Summary = summary;
                return View("Index", new ImportViewModel());
            }

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (model.Mode == "Overwrite")
            {
                // Chỉ xóa các bảng nghiệp vụ; tuyệt đối không truy cập các bảng AspNet* của Identity.
                await db.KetQuaNgoaiNgus.ExecuteDeleteAsync(cancellationToken);
                await db.SinhViens.ExecuteDeleteAsync(cancellationToken);
                await db.LanguageStandardRules.ExecuteDeleteAsync(cancellationToken);
                await db.ChuongTrinhDaoTaos.ExecuteDeleteAsync(cancellationToken);
                await db.KhoaNganhs.ExecuteDeleteAsync(cancellationToken);
                await db.AcademicCohorts.ExecuteDeleteAsync(cancellationToken);
            }

            ImportMajors(workbook.Worksheet("KhoaNganh"), model.Mode, summary);
            await db.SaveChangesAsync(cancellationToken);
            ImportCohorts(workbook.Worksheet("KhoaHoc"), model.Mode, summary);
            await db.SaveChangesAsync(cancellationToken);
            ImportPrograms(workbook.Worksheet("ChuongTrinh"), model.Mode, summary);
            await db.SaveChangesAsync(cancellationToken);
            ImportStudents(workbook.Worksheet("SinhVien"), model.Mode, summary);
            await db.SaveChangesAsync(cancellationToken);
            ImportResults(workbook.Worksheet("KetQua"), model.Mode, summary);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            ViewBag.Summary = summary;
            return View("Index", new ImportViewModel());
        }
        catch (InvalidDataException exception)
        {
            summary.Errors.Add(exception.Message);
            ViewBag.Summary = summary;
            return View("Index", new ImportViewModel());
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Lỗi lưu dữ liệu Excel vào cơ sở dữ liệu nghiệp vụ HUMG.");
            summary.Inserted = 0;
            summary.Updated = 0;
            summary.Errors.Add("Giao dịch đã được hoàn tác do vi phạm ràng buộc. Hãy kiểm tra mã duy nhất và quan hệ giữa các sheet.");
            ViewBag.Summary = summary;
            return View("Index", new ImportViewModel());
        }
    }

    private void ImportMajors(IXLWorksheet sheet, string mode, ImportSummaryViewModel summary)
    {
        foreach (var row in DataRows(sheet))
        {
            var code = Cell(row, 1);
            var name = Cell(row, 2);
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            {
                AddRowError(summary, sheet, row, "Thiếu mã ngành hoặc tên ngành.");
                continue;
            }
            var entity = db.KhoaNganhs.Local.FirstOrDefault(x => x.Code == code) ??
                         db.KhoaNganhs.FirstOrDefault(x => x.Code == code);
            if (entity is not null && mode == "Overwrite")
            {
                AddRowError(summary, sheet, row, $"Mã ngành '{code}' bị trùng trong tệp.");
            }
            else if (entity is not null)
            {
                entity.Name = name;
                entity.FacultyName = Cell(row, 3);
                summary.Updated++;
            }
            else
            {
                db.KhoaNganhs.Add(new KhoaNganh { Code = code, Name = name, FacultyName = Cell(row, 3) });
                summary.Inserted++;
            }
        }
    }

    private void ImportCohorts(IXLWorksheet sheet, string mode, ImportSummaryViewModel summary)
    {
        foreach (var row in DataRows(sheet))
        {
            var code = Cell(row, 1);
            var name = Cell(row, 2);
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) ||
                !int.TryParse(Cell(row, 3), out var startYear) || startYear is < 2000 or > 2100)
            {
                AddRowError(summary, sheet, row, "Mã khóa, tên khóa hoặc năm bắt đầu không hợp lệ.");
                continue;
            }
            var entity = db.AcademicCohorts.Local.FirstOrDefault(x => x.Code == code) ??
                         db.AcademicCohorts.FirstOrDefault(x => x.Code == code);
            if (entity is not null && mode == "Overwrite")
            {
                AddRowError(summary, sheet, row, $"Mã khóa '{code}' bị trùng trong tệp.");
            }
            else if (entity is not null)
            {
                entity.Name = name;
                entity.StartYear = startYear;
                summary.Updated++;
            }
            else
            {
                db.AcademicCohorts.Add(new AcademicCohort { Code = code, Name = name, StartYear = startYear });
                summary.Inserted++;
            }
        }
    }

    private void ImportPrograms(IXLWorksheet sheet, string mode, ImportSummaryViewModel summary)
    {
        foreach (var row in DataRows(sheet))
        {
            var code = Cell(row, 1);
            var majorCode = Cell(row, 2);
            var name = Cell(row, 3);
            var requiredLevel = Cell(row, 4);
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(requiredLevel))
            {
                AddRowError(summary, sheet, row, "Thiếu mã chương trình, tên chương trình hoặc chuẩn đầu ra.");
                continue;
            }
            var major = db.KhoaNganhs.Local.FirstOrDefault(x => x.Code == majorCode) ??
                        db.KhoaNganhs.FirstOrDefault(x => x.Code == majorCode);
            if (major is null)
            {
                AddRowError(summary, sheet, row, $"Không tìm thấy mã ngành '{majorCode}'.");
                continue;
            }
            if (!TryDecimalCell(row, 5, out var requiredScore) || requiredScore is < 0 or > 990)
            {
                AddRowError(summary, sheet, row, "Điểm chuẩn phải là số từ 0 đến 990.");
                continue;
            }
            var examType = Cell(row, 6);
            if (!TryDecimalCell(row, 7, out var minimumScore) || minimumScore is < 0 or > 990)
            {
                AddRowError(summary, sheet, row, "Điểm quy đổi tối thiểu phải là số từ 0 đến 990.");
                continue;
            }
            var minimumLevel = Cell(row, 8);
            if (string.IsNullOrWhiteSpace(examType) ||
                (!minimumScore.HasValue && string.IsNullOrWhiteSpace(minimumLevel)))
            {
                AddRowError(summary, sheet, row, "Thiếu loại chứng chỉ hoặc ngưỡng quy đổi.");
                continue;
            }

            var entity = db.ChuongTrinhDaoTaos.Local.FirstOrDefault(x => x.Code == code) ??
                         db.ChuongTrinhDaoTaos.Include(x => x.StandardRules).FirstOrDefault(x => x.Code == code);
            if (entity is not null && mode == "Overwrite")
            {
                AddRowError(summary, sheet, row, $"Mã chương trình '{code}' bị trùng trong tệp.");
                continue;
            }
            if (entity is not null)
            {
                entity.KhoaNganhId = major.Id;
                entity.Name = name;
                entity.RequiredLevel = requiredLevel;
                entity.RequiredScore = requiredScore;
                summary.Updated++;
            }
            else
            {
                entity = new ChuongTrinhDaoTao
                {
                    KhoaNganhId = major.Id,
                    Code = code,
                    Name = name,
                    RequiredLevel = requiredLevel,
                    RequiredScore = requiredScore
                };
                db.ChuongTrinhDaoTaos.Add(entity);
                summary.Inserted++;
            }

            var rule = entity.StandardRules.FirstOrDefault(x =>
                string.Equals(x.ExamType, examType, StringComparison.OrdinalIgnoreCase));
            if (rule is null)
            {
                entity.StandardRules.Add(new LanguageStandardRule
                {
                    ExamType = examType,
                    MinimumScore = minimumScore,
                    MinimumLevel = minimumLevel
                });
            }
            else
            {
                rule.MinimumScore = minimumScore;
                rule.MinimumLevel = minimumLevel;
            }
        }
    }

    private void ImportStudents(IXLWorksheet sheet, string mode, ImportSummaryViewModel summary)
    {
        foreach (var row in DataRows(sheet))
        {
            var code = Cell(row, 1);
            var name = Cell(row, 2);
            var email = Cell(row, 3);
            var cohortCode = Cell(row, 4);
            var programCode = Cell(row, 5);
            var cohort = db.AcademicCohorts.Local.FirstOrDefault(x => x.Code == cohortCode) ??
                         db.AcademicCohorts.FirstOrDefault(x => x.Code == cohortCode);
            var program = db.ChuongTrinhDaoTaos.Local.FirstOrDefault(x => x.Code == programCode) ??
                          db.ChuongTrinhDaoTaos.FirstOrDefault(x => x.Code == programCode);
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) ||
                !System.Net.Mail.MailAddress.TryCreate(email, out _) || cohort is null || program is null)
            {
                AddRowError(summary, sheet, row, "Thiếu dữ liệu sinh viên hoặc mã khóa/chương trình/email không hợp lệ.");
                continue;
            }
            var entity = db.SinhViens.Local.FirstOrDefault(x => x.MaSinhVien == code) ??
                         db.SinhViens.FirstOrDefault(x => x.MaSinhVien == code);
            if (entity is not null && mode == "Overwrite")
            {
                AddRowError(summary, sheet, row, $"Mã sinh viên '{code}' bị trùng trong tệp.");
            }
            else if (entity is not null)
            {
                entity.HoTen = name;
                entity.Email = email;
                entity.AcademicCohortId = cohort.Id;
                entity.ChuongTrinhDaoTaoId = program.Id;
                summary.Updated++;
            }
            else if (entity is null || mode == "Overwrite")
            {
                db.SinhViens.Add(new SinhVien
                {
                    MaSinhVien = code,
                    HoTen = name,
                    Email = email,
                    AcademicCohortId = cohort.Id,
                    ChuongTrinhDaoTaoId = program.Id
                });
                summary.Inserted++;
            }
            else
            {
                summary.Skipped++;
            }
        }
    }

    private void ImportResults(IXLWorksheet sheet, string mode, ImportSummaryViewModel summary)
    {
        foreach (var row in DataRows(sheet))
        {
            var studentCode = Cell(row, 1);
            var student = db.SinhViens.Local.FirstOrDefault(x => x.MaSinhVien == studentCode) ??
                          db.SinhViens.FirstOrDefault(x => x.MaSinhVien == studentCode);
            var examType = Cell(row, 2).ToUpperInvariant();
            if (!TryDecimalCell(row, 3, out var score) || score is < 0 or > 990)
            {
                AddRowError(summary, sheet, row, "Điểm chứng chỉ phải là số từ 0 đến 990.");
                continue;
            }
            var level = Cell(row, 4);
            var dateCell = row.Cell(5);
            var issueDate = dateCell.DataType == XLDataType.DateTime
                ? dateCell.GetDateTime().Date
                : DateTime.TryParseExact(Cell(row, 5), ["yyyy-MM-dd", "dd/MM/yyyy", "M/d/yyyy"],
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    ? date.Date
                    : DateTime.MinValue;
            var examCode = Cell(row, 6);
            var statusText = Cell(row, 7);
            if (student is null || string.IsNullOrWhiteSpace(examType) ||
                (!score.HasValue && string.IsNullOrWhiteSpace(level)) || issueDate == DateTime.MinValue ||
                string.IsNullOrWhiteSpace(examCode) ||
                !Enum.TryParse<VerificationStatus>(statusText, true, out var status))
            {
                AddRowError(summary, sheet, row, "Dữ liệu kết quả không hợp lệ hoặc sinh viên chưa được nhập.");
                continue;
            }
            var entity = db.KetQuaNgoaiNgus.Local.FirstOrDefault(x => x.ExamCode == examCode) ??
                         db.KetQuaNgoaiNgus.FirstOrDefault(x => x.ExamCode == examCode);
            if (entity is not null && mode == "Overwrite")
            {
                AddRowError(summary, sheet, row, $"Mã chứng chỉ '{examCode}' bị trùng trong tệp.");
            }
            else if (entity is not null)
            {
                entity.SinhVienId = student.Id;
                entity.ExamType = examType;
                entity.Score = score;
                entity.Level = level;
                entity.IssueDate = issueDate;
                entity.VerificationStatus = status;
                summary.Updated++;
            }
            else if (entity is null || mode == "Overwrite")
            {
                db.KetQuaNgoaiNgus.Add(new KetQuaNgoaiNgu
                {
                    SinhVienId = student.Id,
                    ExamType = examType,
                    Score = score,
                    Level = level,
                    IssueDate = issueDate,
                    ExamCode = examCode,
                    VerificationStatus = status
                });
                summary.Inserted++;
            }
            else
            {
                summary.Skipped++;
            }
        }
    }

    private static IXLRangeRow[] DataRows(IXLWorksheet sheet) =>
        sheet.RangeUsed()?.RowsUsed().Skip(1).ToArray() ?? [];

    private static string Cell(IXLRangeRow row, int column) =>
        row.Cell(column).GetFormattedString().Trim();

    private static bool TryDecimalCell(IXLRangeRow row, int column, out decimal? value)
    {
        var cell = row.Cell(column);
        if (cell.IsEmpty())
        {
            value = null;
            return true;
        }
        if (cell.DataType == XLDataType.Number)
        {
            value = Convert.ToDecimal(cell.GetDouble(), CultureInfo.InvariantCulture);
            return true;
        }
        var text = cell.GetFormattedString().Trim();
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariantValue) ||
            decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out invariantValue))
        {
            value = invariantValue;
            return true;
        }
        value = null;
        return false;
    }

    private static void AddRowError(ImportSummaryViewModel summary, IXLWorksheet sheet, IXLRangeRow row, string error)
    {
        summary.Skipped++;
        summary.Errors.Add($"{sheet.Name} dòng {row.RowNumber()}: {error}");
    }

    private static void AddSheet(XLWorkbook workbook, string sheetName, params string[] headers)
    {
        var sheet = workbook.Worksheets.Add(sheetName);
        for (var index = 0; index < headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = headers[index];
            sheet.Cell(1, index + 1).Style.Font.Bold = true;
        }
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
    }
}
