using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using Student_Information_Management_System.Models;

namespace Student_Information_Management_System.Controllers;

[Authorize(Roles = "Faculty")]
public class GradeController : Controller
{
    private readonly IGradeService _gradeService;
    private readonly IFacultyService _facultyService;

    public GradeController(IGradeService gradeService, IFacultyService facultyService)
    {
        _gradeService = gradeService;
        _facultyService = facultyService;
    }

    // Get the current faculty member's ID.
    private async Task<int?> GetCurrentFacultyIdAsync()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userId is null) return null;
        var faculty = await _facultyService.GetByUserIdAsync(userId);
        return faculty?.Id;
    }

    // GET /Grade/MyClasses – Assigned class sections.
    public async Task<IActionResult> MyClasses()
    {
        var facultyId = await GetCurrentFacultyIdAsync();
        if (facultyId is null)
        {
            TempData["Error"] = "Your faculty profile could not be found.";
            return RedirectToAction("Index", "Home");
        }

        var classes = await _facultyService.GetMyClassesAsync(facultyId.Value);
        var vm = new MyClassesViewModel
        {
            Classes = classes.Select(c => new ClassSectionRowViewModel
            {
                Id = c.Id,
                CourseCode = c.CourseCode,
                CourseName = c.CourseName,
                Credits = c.Credits,
                FacultyName = c.FacultyName,
                Semester = c.Semester,
                Schedule = c.Schedule,
                RegisteredCount = c.RegisteredCount,
                MaxStudents = c.MaxStudents,
                IsFull = c.IsFull
            }).ToList()
        };
        return View(vm);
    }

    // GET /Grade/GradeSheet/5 – Gradebook for a class section.
    public async Task<IActionResult> GradeSheet(int id)
    {
        var facultyId = await GetCurrentFacultyIdAsync();
        if (facultyId is null)
        {
            TempData["Error"] = "Your faculty profile could not be found.";
            return RedirectToAction(nameof(MyClasses));
        }

        var result = await _gradeService.GetClassGradesAsync(facultyId.Value, id);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(MyClasses));
        }

        // Get the class section details for the page heading.
        var classes = await _facultyService.GetMyClassesAsync(facultyId.Value);
        var section = classes.FirstOrDefault(c => c.Id == id);

        var vm = new GradeSheetViewModel
        {
            ClassSectionId = id,
            CourseCode = section?.CourseCode ?? string.Empty,
            CourseName = section?.CourseName ?? string.Empty,
            Semester = section?.Semester ?? string.Empty,
            Entries = result.Data!.Select(g => new GradeEntryViewModel
            {
                EnrollmentId = g.EnrollmentId,
                StudentCode = g.StudentCode,
                StudentName = g.StudentName,
                ProcessScore = g.ProcessScore,
                MidtermScore = g.MidtermScore,
                FinalScore = g.FinalScore,
                TotalScore10 = g.TotalScore10,
                Score4 = g.Score4,
                LetterGrade = g.LetterGrade
            }).ToList()
        };
        return View(vm);
    }

    // POST /Grade/SaveGrades
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGrades(GradeSheetViewModel vm)
    {
        var facultyId = await GetCurrentFacultyIdAsync();
        if (facultyId is null)
        {
            TempData["Error"] = "Your faculty profile could not be found.";
            return RedirectToAction(nameof(MyClasses));
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "The grade data is invalid. Scores must be between 0 and 10.";
            return RedirectToAction(nameof(GradeSheet), new { id = vm.ClassSectionId });
        }

        var grades = vm.Entries.Select(e => new UpdateGradeDto
        {
            EnrollmentId = e.EnrollmentId,
            ProcessScore = e.ProcessScore,
            MidtermScore = e.MidtermScore,
            FinalScore = e.FinalScore
        });

        var result = await _gradeService.SaveGradesAsync(facultyId.Value, vm.ClassSectionId, grades);
        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Grades saved successfully.";

        return RedirectToAction(nameof(GradeSheet), new { id = vm.ClassSectionId });
    }
}
