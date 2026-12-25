using System.Diagnostics;
using BaiThi2512.Data;
using Microsoft.AspNetCore.Mvc;
using BaiThi2512.Models;
using BaiThi2512.Models.ViewModels;
using BaiThi2512.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace BaiThi2512.Controllers;

public class HomeController(
    ApplicationDbContext db,
    GraduationStandardService graduationService) : Controller
{
    [Authorize]
    public async Task<IActionResult> Index()
    {
        var students = await db.SinhViens.Include(x => x.ChuongTrinhDaoTao)
            .OrderBy(x => x.MaSinhVien).AsNoTracking().ToListAsync();
        var statuses = await graduationService.GetStatusesAsync(students);
        var rows = statuses.Values.OrderBy(x => x.StudentCode).ToArray();
        return View(new DashboardViewModel
        {
            StudentCount = rows.Length,
            PassedCount = rows.Count(x => x.Status == "Đạt chuẩn"),
            NotPassedCount = rows.Count(x => x.Status == "Chưa đạt chuẩn"),
            PendingCount = rows.Count(x => x.Status == "Chờ duyệt"),
            RecentStudents = rows.Take(8).ToArray()
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
