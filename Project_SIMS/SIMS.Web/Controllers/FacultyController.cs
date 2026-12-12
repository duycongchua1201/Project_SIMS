using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Faculty,Administrator")]
public class FacultyController : Controller
{
    private readonly IFacultyService _facultyService;
    private readonly IGradeQuery _gradeQuery;
    private readonly IGradeCommand _gradeCommand;

    public FacultyController(
        IFacultyService facultyService,
        IGradeQuery gradeQuery,
        IGradeCommand gradeCommand)
    {
        _facultyService = facultyService;
        _gradeQuery = gradeQuery;
        _gradeCommand = gradeCommand;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var courses = await _facultyService.GetAssignedCoursesAsync(userId);
        var dashboard = await _gradeQuery.GetDashboardAsync(userId);
        if (!dashboard.Succeeded) return Forbid();

        ViewBag.Dashboard = dashboard.Data;
        return View(courses);
    }

    public async Task<IActionResult> CourseGrades(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var result = await _gradeQuery.GetGradebookAsync(userId, id);
        if (!result.Succeeded) return Forbid();

        ViewBag.CourseId = id;
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGrade(Guid courseId, Guid studentId, Guid semesterId, double? grade)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var result = await _gradeCommand.SaveGradeAsync(userId, courseId, studentId, semesterId, grade);
        if (!result.Succeeded)
            TempData["ErrorMessage"] = result.Error;
        else
            TempData["SuccessMessage"] = "Grade updated successfully.";

        return RedirectToAction(nameof(CourseGrades), new { id = courseId });
    }
}
