using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Common;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public sealed class DashboardService : IDashboardService
{
    private const int RecentItemsLimit = 5;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStudentService _studentService;

    public DashboardService(IUnitOfWork unitOfWork, IStudentService studentService)
    {
        _unitOfWork = unitOfWork;
        _studentService = studentService;
    }

    public async Task<AdministratorDashboardDto> GetAdministratorDashboardAsync()
    {
        var students = await _unitOfWork.Students.GetAllAsync();
        var recentEnrollments = await _unitOfWork.Enrollments.GetRecentAsync(RecentItemsLimit);
        var activeStudents = await _unitOfWork.Students.CountAsync(student =>
            student.Enrollments.Any(enrollment => enrollment.Status == EnrollmentStatus.Registered));

        return new AdministratorDashboardDto
        {
            TotalStudents = await _unitOfWork.Students.CountAsync(),
            ActiveStudents = activeStudents,
            TotalCourses = await _unitOfWork.Courses.CountAsync(),
            TotalFaculty = await _unitOfWork.Faculties.CountAsync(),
            RecentStudents = students
                .OrderByDescending(student => student.CreatedAt)
                .Take(RecentItemsLimit)
                .Select(student => new RecentStudentDto(
                    student.StudentCode,
                    student.FullName,
                    student.Major,
                    student.CreatedAt))
                .ToList(),
            RecentActivities = recentEnrollments
                .Select(enrollment => new AcademicActivityDto(
                    "Course registration",
                    $"{enrollment.Student.FullName} registered for {enrollment.ClassSection.Course.CourseCode} · {enrollment.ClassSection.Course.Name}",
                    enrollment.CreatedAt,
                    "enrollment"))
                .ToList()
        };
    }

    public async Task<FacultyDashboardDto?> GetFacultyDashboardAsync(string userId)
    {
        var faculty = await _unitOfWork.Faculties.GetByUserIdAsync(userId);
        if (faculty is null)
            return null;

        var sections = (await _unitOfWork.ClassSections.GetByFacultyAsync(faculty.Id)).ToList();
        var courseRows = sections.Select(section =>
        {
            var enrolled = section.Enrollments
                .Where(enrollment => enrollment.Status == EnrollmentStatus.Registered)
                .ToList();
            return new FacultyCourseDto(
                section.Id,
                section.Course.CourseCode,
                section.Course.Name,
                section.Semester,
                enrolled.Count,
                enrolled.Count(enrollment => enrollment.Grade?.TotalScore10.HasValue == true));
        }).ToList();

        var activities = sections
            .SelectMany(section => section.Enrollments
                .Where(enrollment => enrollment.Status != EnrollmentStatus.Cancelled)
                .Select(enrollment => new AcademicActivityDto(
                    enrollment.Grade is null ? "Student enrolled" : "Grade updated",
                    $"{enrollment.Student.FullName} · {section.Course.CourseCode} · {section.Semester}",
                    enrollment.Grade?.UpdatedAt ?? enrollment.Grade?.CreatedAt ?? enrollment.CreatedAt,
                    enrollment.Grade is null ? "enrollment" : "grade")))
            .OrderByDescending(activity => activity.OccurredAt)
            .Take(RecentItemsLimit)
            .ToList();

        return new FacultyDashboardDto
        {
            FacultyName = faculty.FullName,
            AssignedCourses = sections.Count,
            TotalEnrolledStudents = courseRows.Sum(course => course.EnrolledStudents),
            GradedStudents = courseRows.Sum(course => course.GradedStudents),
            StudentsToGrade = courseRows.Sum(course => course.EnrolledStudents - course.GradedStudents),
            Courses = courseRows,
            RecentActivities = activities
        };
    }

    public async Task<StudentDashboardDto?> GetStudentDashboardAsync(string userId)
    {
        var studentProfile = await _unitOfWork.Students.GetByUserIdAsync(userId);
        if (studentProfile is null)
            return null;

        var student = await _unitOfWork.Students.GetWithEnrollmentsAsync(studentProfile.Id);
        if (student is null)
            return null;

        var transcript = await _studentService.GetTranscriptAsync(student.Id);
        var currentSemester = student.Enrollments
            .Where(enrollment => enrollment.Status == EnrollmentStatus.Registered)
            .Select(enrollment => enrollment.ClassSection.Semester)
            .OrderByDescending(semester => semester)
            .FirstOrDefault();
        var currentSemesterGrades = transcript?.Items
            .Where(item => item.Semester == currentSemester && item.Score4.HasValue)
            .Select(item => (item.Score4!.Value, item.Credits))
            .ToList() ?? [];

        var courses = student.Enrollments
            .Where(enrollment => currentSemester is not null &&
                                 enrollment.Status == EnrollmentStatus.Registered &&
                                 enrollment.ClassSection.Semester == currentSemester)
            .OrderBy(enrollment => enrollment.ClassSection.Course.CourseCode)
            .Select(enrollment => new StudentCourseDto(
                enrollment.ClassSection.Course.CourseCode,
                enrollment.ClassSection.Course.Name,
                enrollment.ClassSection.Semester,
                enrollment.ClassSection.Schedule,
                enrollment.Status.ToString()))
            .ToList();

        var recentResults = student.Enrollments
            .Where(enrollment => enrollment.Grade?.TotalScore10.HasValue == true)
            .OrderByDescending(enrollment => enrollment.Grade!.UpdatedAt ?? enrollment.Grade.CreatedAt)
            .Take(RecentItemsLimit)
            .Select(enrollment => new StudentResultDto(
                enrollment.ClassSection.Course.CourseCode,
                enrollment.ClassSection.Course.Name,
                enrollment.ClassSection.Semester,
                enrollment.Grade!.TotalScore10,
                GradeCalculator.ToLetter(enrollment.Grade.TotalScore10!.Value),
                enrollment.Grade.UpdatedAt ?? enrollment.Grade.CreatedAt))
            .ToList();

        return new StudentDashboardDto
        {
            StudentCode = student.StudentCode,
            FullName = student.FullName,
            Email = student.Email,
            Major = student.Major,
            EnrollmentYear = student.EnrollmentYear,
            CurrentSemester = currentSemester,
            CurrentGpa = currentSemesterGrades.Count > 0
                ? GradeCalculator.CalculateCpa(currentSemesterGrades)
                : null,
            AccumulatedCredits = transcript?.TotalCredits ?? 0,
            Courses = courses,
            RecentResults = recentResults
        };
    }
}
