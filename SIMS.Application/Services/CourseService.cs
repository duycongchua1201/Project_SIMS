using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Mappings;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class CourseService : ICourseService
{
    private readonly IUnitOfWork _uow;

    public CourseService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<CourseDto>> GetAllAsync() =>
        (await _uow.Courses.GetAllAsync()).OrderBy(c => c.CourseCode).Select(c => c.ToDto());

    public async Task<CourseDto?> GetByIdAsync(int id) =>
        (await _uow.Courses.GetByIdAsync(id))?.ToDto();

    public async Task<Result<CourseDto>> CreateAsync(SaveCourseDto dto)
    {
        if (dto.Credits <= 0) return Result<CourseDto>.Fail("Credits must be greater than zero.");
        if (await _uow.Courses.CourseCodeExistsAsync(dto.CourseCode))
            return Result<CourseDto>.Fail($"Course code '{dto.CourseCode}' already exists.");

        var course = new Course
        {
            CourseCode = dto.CourseCode.Trim(),
            Name = dto.Name.Trim(),
            Credits = dto.Credits,
            Description = dto.Description
        };

        await _uow.Courses.AddAsync(course);
        await _uow.SaveChangesAsync();
        return Result<CourseDto>.Success(course.ToDto());
    }

    public async Task<Result> UpdateAsync(SaveCourseDto dto)
    {
        if (dto.Credits <= 0) return Result.Fail("Credits must be greater than zero.");

        var course = await _uow.Courses.GetByIdAsync(dto.Id);
        if (course is null) return Result.Fail("Course not found.");

        course.Name = dto.Name.Trim();
        course.Credits = dto.Credits;
        course.Description = dto.Description;

        _uow.Courses.Update(course);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var course = await _uow.Courses.GetByIdAsync(id);
        if (course is null) return Result.Fail("Course not found.");

        var inUse = (await _uow.ClassSections.FindAsync(c => c.CourseId == id)).Any();
        if (inUse) return Result.Fail("This course has class sections and cannot be deleted.");

        _uow.Courses.Remove(course);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }
}
