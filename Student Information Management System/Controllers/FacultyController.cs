using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using Student_Information_Management_System.Models;

namespace Student_Information_Management_System.Controllers;

[Authorize(Roles = "Administrator")]
public class FacultyController : Controller
{
    private readonly IFacultyService _facultyService;
    private readonly IIdentityService _identityService;

    public FacultyController(IFacultyService facultyService, IIdentityService identityService)
    {
        _facultyService = facultyService;
        _identityService = identityService;
    }

    // GET /Faculty
    public async Task<IActionResult> Index()
    {
        var faculties = await _facultyService.GetAllAsync();
        var vm = new FacultyIndexViewModel
        {
            Faculties = faculties.Select(f => new FacultyRowViewModel
            {
                Id = f.Id,
                FacultyCode = f.FacultyCode,
                FullName = f.FullName,
                Department = f.Department,
                Email = f.Email
            }).ToList()
        };
        return View(vm);
    }

    // GET /Faculty/Create
    public IActionResult Create() => View(new CreateFacultyViewModel());

    // POST /Faculty/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateFacultyViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        // 1. Create the Identity account.
        var identityResult = await _identityService.CreateUserAsync(vm.Email, vm.Password, "Faculty");
        if (!identityResult.Succeeded)
        {
            ModelState.AddModelError(string.Empty, identityResult.Error!);
            return View(vm);
        }

        // 2. Create the faculty record.
        var dto = new CreateFacultyDto
        {
            FacultyCode = vm.FacultyCode,
            FullName = vm.FullName,
            Department = vm.Department,
            Email = vm.Email
        };
        var result = await _facultyService.CreateAsync(dto, identityResult.Data!);
        if (!result.Succeeded)
        {
            await _identityService.DeleteUserAsync(identityResult.Data!);
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(vm);
        }

        TempData["Success"] = $"Faculty member {vm.FullName} was added successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Faculty/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var faculty = await _facultyService.GetByIdAsync(id);
        if (faculty is null) return NotFound();

        var vm = new EditFacultyViewModel
        {
            Id = faculty.Id,
            FacultyCode = faculty.FacultyCode,
            Email = faculty.Email,
            FullName = faculty.FullName,
            Department = faculty.Department
        };
        return View(vm);
    }

    // POST /Faculty/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditFacultyViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var dto = new UpdateFacultyDto
        {
            Id = vm.Id,
            FullName = vm.FullName,
            Department = vm.Department
        };
        var result = await _facultyService.UpdateAsync(dto);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return View(vm);
        }

        TempData["Success"] = "Faculty member details updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Faculty/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var faculty = await _facultyService.GetByIdAsync(id);
        if (faculty is null)
        {
            TempData["Error"] = "Faculty member not found.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _facultyService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrEmpty(faculty.UserId))
            await _identityService.DeleteUserAsync(faculty.UserId);

        TempData["Success"] = $"Faculty member {faculty.FullName} was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
