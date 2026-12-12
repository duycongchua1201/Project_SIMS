using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Mappings;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class FacultyService : IFacultyService
{
    private readonly IUnitOfWork _uow;

    public FacultyService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<FacultyDto>> GetAllAsync() =>
        (await _uow.Faculties.GetAllAsync()).OrderBy(f => f.FacultyCode).Select(f => f.ToDto());

    public async Task<FacultyDto?> GetByIdAsync(int id) =>
        (await _uow.Faculties.GetByIdAsync(id))?.ToDto();

    public async Task<FacultyDto?> GetByUserIdAsync(string userId) =>
        (await _uow.Faculties.GetByUserIdAsync(userId))?.ToDto();

    public async Task<Result<FacultyDto>> CreateAsync(CreateFacultyDto dto, string userId)
    {
        var exists = (await _uow.Faculties.FindAsync(f => f.FacultyCode == dto.FacultyCode)).Any();
        if (exists) return Result<FacultyDto>.Fail($"Faculty code '{dto.FacultyCode}' already exists.");

        var faculty = new Faculty
        {
            FacultyCode = dto.FacultyCode.Trim(),
            FullName = dto.FullName.Trim(),
            Department = dto.Department,
            Email = dto.Email.Trim(),
            UserId = userId
        };

        await _uow.Faculties.AddAsync(faculty);
        await _uow.SaveChangesAsync();
        return Result<FacultyDto>.Success(faculty.ToDto());
    }

    public async Task<Result> UpdateAsync(UpdateFacultyDto dto)
    {
        var faculty = await _uow.Faculties.GetByIdAsync(dto.Id);
        if (faculty is null) return Result.Fail("Faculty member not found.");

        faculty.FullName = dto.FullName.Trim();
        faculty.Department = dto.Department;

        _uow.Faculties.Update(faculty);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var faculty = await _uow.Faculties.GetByIdAsync(id);
        if (faculty is null) return Result.Fail("Faculty member not found.");

        var hasClasses = (await _uow.ClassSections.FindAsync(c => c.FacultyId == id)).Any();
        if (hasClasses) return Result.Fail("This faculty member is assigned to class sections and cannot be deleted.");

        _uow.Faculties.Remove(faculty);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<IEnumerable<ClassSectionDto>> GetMyClassesAsync(int facultyId)
    {
        var faculty = await _uow.Faculties.GetByIdAsync(facultyId);
        var classes = await _uow.ClassSections.GetByFacultyAsync(facultyId);
        return classes.Select(c => c.ToDto(faculty?.FullName));
    }
}
