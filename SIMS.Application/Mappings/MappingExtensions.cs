using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Mappings;

public static class MappingExtensions
{
    public static StudentDto ToDto(this Student s) => new()
    {
        Id = s.Id,
        StudentCode = s.StudentCode,
        FullName = s.FullName,
        DateOfBirth = s.DateOfBirth,
        Gender = s.Gender,
        PhoneNumber = s.PhoneNumber,
        Address = s.Address,
        Email = s.Email,
        Major = s.Major,
        EnrollmentYear = s.EnrollmentYear,
        UserId = s.UserId
    };

    public static FacultyDto ToDto(this Faculty f) => new()
    {
        Id = f.Id,
        FacultyCode = f.FacultyCode,
        FullName = f.FullName,
        Department = f.Department,
        Email = f.Email,
        UserId = f.UserId
    };

    public static CourseDto ToDto(this Course c) => new()
    {
        Id = c.Id,
        CourseCode = c.CourseCode,
        Name = c.Name,
        Credits = c.Credits,
        Description = c.Description
    };

    public static ClassSectionDto ToDto(this ClassSection c, string? facultyName = null, bool isRegistered = false) => new()
    {
        Id = c.Id,
        CourseId = c.CourseId,
        CourseCode = c.Course?.CourseCode ?? string.Empty,
        CourseName = c.Course?.Name ?? string.Empty,
        Credits = c.Course?.Credits ?? 0,
        FacultyId = c.FacultyId,
        FacultyName = c.Faculty?.FullName ?? facultyName ?? string.Empty,
        Semester = c.Semester,
        MaxStudents = c.MaxStudents,
        RegisteredCount = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Registered),
        Schedule = c.Schedule,
        IsRegistered = isRegistered
    };

    public static EnrollmentDto ToDto(this Enrollment e) => new()
    {
        Id = e.Id,
        ClassSectionId = e.ClassSectionId,
        CourseCode = e.ClassSection?.Course?.CourseCode ?? string.Empty,
        CourseName = e.ClassSection?.Course?.Name ?? string.Empty,
        Credits = e.ClassSection?.Course?.Credits ?? 0,
        Semester = e.ClassSection?.Semester ?? string.Empty,
        Status = e.Status.ToString(),
        EnrolledAt = e.EnrolledAt
    };
}