using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Mappings;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class StudentService : IStudentService
{
    private readonly IUnitOfWork _uow;

    public StudentService(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<StudentDto>> GetPagedAsync(string? search, string? major, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var (students, totalCount) = await _uow.Students.GetPagedAsync(search, major, page, pageSize);

        return new PagedResult<StudentDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Items = students.Select(s => s.ToDto()).ToList()
        };
    }

    public async Task<StudentDto?> GetByIdAsync(int id) =>
        (await _uow.Students.GetByIdAsync(id))?.ToDto();

    public async Task<StudentDto?> GetByUserIdAsync(string userId) =>
        (await _uow.Students.GetByUserIdAsync(userId))?.ToDto();

    public async Task<Result<StudentDto>> CreateAsync(CreateStudentDto dto, string userId)
    {
        if (await _uow.Students.StudentCodeExistsAsync(dto.StudentCode))
            return Result<StudentDto>.Fail($"Student ID '{dto.StudentCode}' already exists.");

        var student = new Student
        {
            StudentCode = dto.StudentCode.Trim(),
            FullName = dto.FullName.Trim(),
            DateOfBirth = dto.DateOfBirth,
            Gender = dto.Gender,
            PhoneNumber = dto.PhoneNumber,
            Address = dto.Address,
            Email = dto.Email.Trim(),
            Major = dto.Major,
            EnrollmentYear = dto.EnrollmentYear,
            UserId = userId
        };

        await _uow.Students.AddAsync(student);
        await _uow.SaveChangesAsync();
        return Result<StudentDto>.Success(student.ToDto());
    }

    public async Task<Result> CreateBatchAsync(IEnumerable<(CreateStudentDto Dto, string UserId)> students)
    {
        foreach (var (dto, userId) in students)
        {
            await _uow.Students.AddAsync(new Student
            {
                StudentCode = dto.StudentCode.Trim(),
                FullName = dto.FullName.Trim(),
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                PhoneNumber = dto.PhoneNumber,
                Address = dto.Address,
                Email = dto.Email.Trim(),
                Major = dto.Major,
                EnrollmentYear = dto.EnrollmentYear,
                UserId = userId
            });
        }

        return await _uow.SaveChangesAsync() > 0
            ? Result.Success()
            : Result.Fail("The student batch could not be saved.");
    }

    public async Task<Result> UpdateAsync(UpdateStudentDto dto)
    {
        var student = await _uow.Students.GetByIdAsync(dto.Id);
        if (student is null) return Result.Fail("Student not found.");

        // StudentCode, Email, and UserId are not editable here.
        student.FullName = dto.FullName.Trim();
        student.DateOfBirth = dto.DateOfBirth;
        student.Gender = dto.Gender;
        student.PhoneNumber = dto.PhoneNumber;
        student.Address = dto.Address;
        student.Major = dto.Major;
        student.EnrollmentYear = dto.EnrollmentYear;

        _uow.Students.Update(student);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var student = await _uow.Students.GetByIdAsync(id);
        if (student is null) return Result.Fail("Student not found.");

        _uow.Students.Remove(student); // Soft delete.
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<StudentTranscriptDto?> GetTranscriptAsync(int studentId)
    {
        var student = await _uow.Students.GetWithEnrollmentsAsync(studentId);
        if (student is null) return null;

        var items = student.Enrollments
            .Select(e => new TranscriptItemDto
            {
                CourseCode = e.ClassSection.Course.CourseCode,
                CourseName = e.ClassSection.Course.Name,
                Credits = e.ClassSection.Course.Credits,
                Semester = e.ClassSection.Semester,
                TotalScore10 = e.Grade?.TotalScore10,
                Score4 = e.Grade?.Score4,
                LetterGrade = e.Grade?.TotalScore10 is double t ? GradeCalculator.ToLetter(t) : null
            })
            .OrderBy(i => i.Semester).ThenBy(i => i.CourseCode)
            .ToList();

        var graded = items.Where(i => i.Score4.HasValue).ToList();

        return new StudentTranscriptDto
        {
            StudentId = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName,
            Items = items,
            TotalCredits = graded.Sum(i => i.Credits),
            Cpa = GradeCalculator.CalculateCpa(graded.Select(i => (i.Score4!.Value, i.Credits)))
        };
    }
}
