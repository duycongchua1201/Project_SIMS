using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using Student_Information_Management_System.Models;

namespace Student_Information_Management_System.Controllers;

public class StudentController : Controller
{
    private readonly IStudentService _studentService;
    private readonly IStudentAccountCreationService _studentAccountCreationService;
    private readonly IIdentityService _identityService;

    public StudentController(
        IStudentService studentService,
        IStudentAccountCreationService studentAccountCreationService,
        IIdentityService identityService)
    {
        _studentService = studentService;
        _studentAccountCreationService = studentAccountCreationService;
        _identityService = identityService;
    }

    // GET /Student?search=&major=&page=1
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Index(string? search, string? major, int page = 1)
    {
        var paged = await _studentService.GetPagedAsync(search, major, page, 10);
        var vm = new StudentIndexViewModel
        {
            Search = search,
            Major = major,
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount,
            Students = paged.Items.Select(s => new StudentRowViewModel
            {
                Id = s.Id,
                StudentCode = s.StudentCode,
                FullName = s.FullName,
                Gender = s.Gender,
                Email = s.Email,
                Major = s.Major,
                EnrollmentYear = s.EnrollmentYear,
                PhoneNumber = s.PhoneNumber
            }).ToList()
        };
        return View(vm);
    }

    // GET /Student/Create
    [Authorize(Roles = "Administrator")]
    public IActionResult Create() => View(new CreateStudentViewModel());

    // POST /Student/Create
    [HttpPost, Authorize(Roles = "Administrator"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStudentViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var dto = new CreateStudentDto
        {
            StudentCode = vm.StudentCode,
            FullName = vm.FullName,
            DateOfBirth = vm.DateOfBirth,
            Gender = vm.Gender,
            PhoneNumber = vm.PhoneNumber,
            Address = vm.Address,
            Email = vm.Email,
            Major = vm.Major,
            EnrollmentYear = vm.EnrollmentYear
        };
        var result = await _studentAccountCreationService.CreateAsync(dto);
        if (!result.Succeeded || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "The student account could not be created.");
            return View(vm);
        }

        TempData["StudentAccountEmail"] = result.Data.Email;
        TempData["StudentTemporaryPassword"] = result.Data.TemporaryPassword;
        return RedirectToAction(nameof(CreatedAccount));
    }

    // GET /Student/Created - credentials are read from TempData once
    [Authorize(Roles = "Administrator")]
    public IActionResult CreatedAccount()
    {
        var email = TempData["StudentAccountEmail"] as string;
        var temporaryPassword = TempData["StudentTemporaryPassword"] as string;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(temporaryPassword))
            return RedirectToAction(nameof(Index));

        return View("Created", new StudentAccountCreatedViewModel
        {
            Email = email,
            TemporaryPassword = temporaryPassword
        });
    }

    // GET /Student/Edit/5
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();

        var vm = new EditStudentViewModel
        {
            Id = student.Id,
            StudentCode = student.StudentCode,
            Email = student.Email,
            FullName = student.FullName,
            DateOfBirth = student.DateOfBirth,
            Gender = student.Gender,
            PhoneNumber = student.PhoneNumber,
            Address = student.Address,
            Major = student.Major,
            EnrollmentYear = student.EnrollmentYear
        };
        return View(vm);
    }

    // POST /Student/Edit/5
    [HttpPost, Authorize(Roles = "Administrator"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditStudentViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var dto = new UpdateStudentDto
        {
            Id = vm.Id,
            FullName = vm.FullName,
            DateOfBirth = vm.DateOfBirth,
            Gender = vm.Gender,
            PhoneNumber = vm.PhoneNumber,
            Address = vm.Address,
            Major = vm.Major,
            EnrollmentYear = vm.EnrollmentYear
        };
        var result = await _studentService.UpdateAsync(dto);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return View(vm);
        }

        TempData["Success"] = "Student details updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Student/Delete/5
    [HttpPost, Authorize(Roles = "Administrator"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null)
        {
            TempData["Error"] = "Student not found.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _studentService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrEmpty(student.UserId))
            await _identityService.DeleteUserAsync(student.UserId);

        // Delete the Identity account.
        TempData["Success"] = $"Student {student.FullName} was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Student/Details/5
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Details(int id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();
        return View(student);
    }

    // GET /Student/MyTranscript  (Student role)
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> MyTranscript()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userId is null) return Unauthorized();

        var student = await _studentService.GetByUserIdAsync(userId);
        if (student is null)
        {
            TempData["Error"] = "Your student profile could not be found.";
            return RedirectToAction("Index", "Home");
        }

        var transcript = await _studentService.GetTranscriptAsync(student.Id);
        if (transcript is null)
        {
            TempData["Error"] = "The transcript could not be loaded.";
            return RedirectToAction("Index", "Home");
        }

        var vm = new TranscriptViewModel
        {
            StudentId = transcript.StudentId,
            StudentCode = transcript.StudentCode,
            FullName = transcript.FullName,
            TotalCredits = transcript.TotalCredits,
            Cpa = transcript.Cpa,
            Items = transcript.Items.Select(i => new TranscriptItemViewModel
            {
                CourseCode = i.CourseCode,
                CourseName = i.CourseName,
                Credits = i.Credits,
                Semester = i.Semester,
                TotalScore10 = i.TotalScore10,
                Score4 = i.Score4,
                LetterGrade = i.LetterGrade
            }).ToList()
        };
        return View(vm);
    }
}
