using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using Student_Information_Management_System.Models;

namespace Student_Information_Management_System.Controllers;

[Authorize(Roles = "Administrator")]
public class CourseController : Controller
{
    private readonly ICourseService _courseService;

    public CourseController(ICourseService courseService) => _courseService = courseService;

    // GET /Course
    public async Task<IActionResult> Index()
    {
        var courses = await _courseService.GetAllAsync();
        var vm = new CourseIndexViewModel
        {
            Courses = courses.Select(c => new CourseRowViewModel
            {
                Id = c.Id,
                CourseCode = c.CourseCode,
                Name = c.Name,
                Credits = c.Credits,
                Description = c.Description
            }).ToList()
        };
        return View(vm);
    }

    // GET /Course/Create
    public IActionResult Create() => View(new SaveCourseViewModel());

    // POST /Course/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveCourseViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var dto = new SaveCourseDto
        {
            Id = 0,
            CourseCode = vm.CourseCode,
            Name = vm.Name,
            Credits = vm.Credits,
            Description = vm.Description
        };
        var result = await _courseService.CreateAsync(dto);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(vm);
        }

        TempData["Success"] = $"Course '{vm.Name}' was added successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Course/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var course = await _courseService.GetByIdAsync(id);
        if (course is null) return NotFound();

        var vm = new SaveCourseViewModel
        {
            Id = course.Id,
            CourseCode = course.CourseCode,
            Name = course.Name,
            Credits = course.Credits,
            Description = course.Description
        };
        return View(vm);
    }

    // POST /Course/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SaveCourseViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var dto = new SaveCourseDto
        {
            Id = vm.Id,
            CourseCode = vm.CourseCode,
            Name = vm.Name,
            Credits = vm.Credits,
            Description = vm.Description
        };
        var result = await _courseService.UpdateAsync(dto);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return View(vm);
        }

        TempData["Success"] = "Course updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Course/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _courseService.DeleteAsync(id);
        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Course deleted successfully.";

        return RedirectToAction(nameof(Index));
    }
}
