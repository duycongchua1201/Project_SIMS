using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public sealed class GradeService : IGradeQuery, IGradeCommand
{
    private readonly IUnitOfWork _unitOfWork;

    public GradeService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<Result<GradebookDto>> GetGradebookAsync(string facultyUserId, Guid courseId)
    {
        var course = await GetAssignedCourseAsync(facultyUserId, courseId);
        if (course is null)
            return Result<GradebookDto>.Fail("You are not assigned to this course.");

        var enrollments = (await _unitOfWork.Repository<Enrollment>()
            .FindAsync(enrollment => enrollment.CourseId == courseId))
            .OrderBy(enrollment => enrollment.Student!.StudentId)
            .ToList();

        var rows = enrollments.Select(enrollment => new GradebookRowDto
        {
            EnrollmentId = enrollment.Id,
            StudentId = enrollment.StudentId,
            SemesterId = enrollment.SemesterId,
            StudentCode = enrollment.Student?.StudentId ?? string.Empty,
            StudentName = GetStudentName(enrollment.Student),
            Grade = enrollment.Grade
        }).ToList();

        return Result<GradebookDto>.Success(new GradebookDto
        {
            CourseId = course.Id,
            CourseCode = course.Code,
            CourseTitle = course.Title,
            StudentCount = rows.Count,
            GradedCount = rows.Count(row => row.IsGraded),
            Students = rows
        });
    }

    public async Task<Result<FacultyGradeDashboardDto>> GetDashboardAsync(string facultyUserId)
    {
        var faculty = (await _unitOfWork.Repository<Faculty>()
            .FindAsync(item => item.UserId == facultyUserId)).FirstOrDefault();
        if (faculty is null)
            return Result<FacultyGradeDashboardDto>.Fail("Faculty profile not found.");

        var courses = (await _unitOfWork.Repository<Course>()
            .FindAsync(course => course.AssignedFacultyId == faculty.Id)).ToList();
        var courseDtos = new List<FacultyCourseGradeDto>();

        foreach (var course in courses)
        {
            var enrollments = (await _unitOfWork.Repository<Enrollment>()
                .FindAsync(enrollment => enrollment.CourseId == course.Id)).ToList();
            courseDtos.Add(new FacultyCourseGradeDto
            {
                CourseId = course.Id,
                CourseCode = course.Code,
                CourseTitle = course.Title,
                Credits = course.Credits,
                EnrolledCount = enrollments.Count,
                GradedCount = enrollments.Count(enrollment => enrollment.Grade.HasValue),
                SemesterId = enrollments.Select(enrollment => (Guid?)enrollment.SemesterId).FirstOrDefault()
            });
        }

        var activity = (await _unitOfWork.Repository<AuditLog>()
            .FindAsync(log => log.UserId == facultyUserId && log.Action == "Grade updated"))
            .OrderByDescending(log => log.CreatedAt)
            .Take(10)
            .Select(log => new GradeActivityDto
            {
                OccurredAt = log.CreatedAt,
                Description = log.Changes
            })
            .ToList();

        return Result<FacultyGradeDashboardDto>.Success(new FacultyGradeDashboardDto
        {
            Courses = courseDtos,
            RecentActivity = activity
        });
    }

    public async Task<Result> SaveGradeAsync(
        string facultyUserId, Guid courseId, Guid studentId, Guid semesterId, double? grade)
    {
        if (!grade.HasValue)
            return Result.Fail("A grade is required.");
        if (grade < 0 || grade > 10)
            return Result.Fail("Grade must be between 0 and 10.");

        var course = await GetAssignedCourseAsync(facultyUserId, courseId);
        if (course is null)
            return Result.Fail("You are not assigned to this course.");

        var enrollment = (await _unitOfWork.Repository<Enrollment>().FindAsync(item =>
            item.CourseId == courseId && item.StudentId == studentId && item.SemesterId == semesterId)).FirstOrDefault();
        if (enrollment is null)
            return Result.Fail("The student is not enrolled in this course.");

        enrollment.Grade = grade;
        _unitOfWork.Repository<Enrollment>().Update(enrollment);
        await _unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
        {
            UserId = facultyUserId,
            Action = "Grade updated",
            EntityName = nameof(Enrollment),
            EntityId = enrollment.Id.ToString(),
            Changes = $"{course.Code}: {GetStudentName(enrollment.Student)} = {grade:0.0}"
        });
        await _unitOfWork.CompleteAsync();
        return Result.Success();
    }

    private async Task<Course?> GetAssignedCourseAsync(string facultyUserId, Guid courseId)
    {
        var faculty = (await _unitOfWork.Repository<Faculty>()
            .FindAsync(item => item.UserId == facultyUserId)).FirstOrDefault();
        if (faculty is null) return null;

        return (await _unitOfWork.Repository<Course>()
            .FindAsync(course => course.Id == courseId && course.AssignedFacultyId == faculty.Id))
            .FirstOrDefault();
    }

    private static string GetStudentName(Student? student) =>
        student?.User is null
            ? student?.StudentId ?? string.Empty
            : $"{student.User.FirstName} {student.User.LastName}".Trim();
}
