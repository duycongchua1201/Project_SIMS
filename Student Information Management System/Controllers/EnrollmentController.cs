using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;
using Student_Information_Management_System.Models;

namespace Student_Information_Management_System.Controllers;

[Authorize(Roles = "Student")]
public class EnrollmentController : Controller
{
    private readonly IEnrollmentService _enrollmentService;
    private readonly IStudentRegistrationFacade _registrationFacade;
    private readonly IStudentService _studentService;

    public EnrollmentController(
        IEnrollmentService enrollmentService,
        IStudentRegistrationFacade registrationFacade,
        IStudentService studentService)
    {
        _enrollmentService = enrollmentService;
        _registrationFacade = registrationFacade;
        _studentService = studentService;
    }

    // Get the current student's ID.
    private async Task<int?> GetCurrentStudentIdAsync()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userId is null) return null;
        var student = await _studentService.GetByUserIdAsync(userId);
        return student?.Id;
    }

    // GET /Enrollment/Browse – Available class sections.
    public async Task<IActionResult> Browse(string? semester)
    {
        var studentId = await GetCurrentStudentIdAsync();
        if (studentId is null)
        {
            TempData["Error"] = "Your student profile could not be found.";
            return RedirectToAction("Index", "Home");
        }

        var semesters = (await _enrollmentService.GetSemestersAsync()).ToList();
        var sections = await _enrollmentService.GetClassesForStudentAsync(studentId.Value, semester);

        var vm = new BrowseClassSectionsViewModel
        {
            SemesterFilter = semester,
            AvailableSemesters = semesters,
            Sections = sections.Select(s => new ClassSectionRowViewModel
            {
                Id = s.Id,
                CourseCode = s.CourseCode,
                CourseName = s.CourseName,
                Credits = s.Credits,
                FacultyName = s.FacultyName,
                Semester = s.Semester,
                Schedule = s.Schedule,
                RegisteredCount = s.RegisteredCount,
                MaxStudents = s.MaxStudents,
                IsFull = s.IsFull,
                IsRegistered = s.IsRegistered
            }).ToList()
        };
        return View(vm);
    }

    // POST /Enrollment/Register
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int classSectionId, string? semester)
    {
        var studentId = await GetCurrentStudentIdAsync();
        if (studentId is null)
        {
            TempData["Error"] = "Your student profile could not be found.";
            return RedirectToAction("Index", "Home");
        }

        var result = await _registrationFacade.RegisterAsync(studentId.Value, classSectionId);
        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Enrollment completed successfully.";

        return RedirectToAction(nameof(Browse), new { semester });
    }

    // GET /Enrollment/MyEnrollments – The student's timetable.
    public async Task<IActionResult> MyEnrollments()
    {
        var studentId = await GetCurrentStudentIdAsync();
        if (studentId is null)
        {
            TempData["Error"] = "Your student profile could not be found.";
            return RedirectToAction("Index", "Home");
        }

        var enrollments = await _enrollmentService.GetMyEnrollmentsAsync(studentId.Value);
        var vm = new MyEnrollmentsViewModel
        {
            Enrollments = enrollments.Select(e => new EnrollmentRowViewModel
            {
                Id = e.Id,
                CourseCode = e.CourseCode,
                CourseName = e.CourseName,
                Credits = e.Credits,
                Semester = e.Semester,
                Status = e.Status,
                EnrolledAt = e.EnrolledAt
            }).ToList()
        };
        return View(vm);
    }

    // POST /Enrollment/Cancel
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int enrollmentId)
    {
        var studentId = await GetCurrentStudentIdAsync();
        if (studentId is null)
        {
            TempData["Error"] = "Your student profile could not be found.";
            return RedirectToAction("Index", "Home");
        }

        var result = await _registrationFacade.CancelAsync(enrollmentId, studentId.Value);
        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Enrollment cancelled successfully.";

        return RedirectToAction(nameof(MyEnrollments));
    }
}
