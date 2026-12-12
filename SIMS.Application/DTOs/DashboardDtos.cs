namespace SIMS.Application.DTOs;

public sealed class AdministratorDashboardDto
{
    public int TotalStudents { get; init; }
    public int ActiveStudents { get; init; }
    public int TotalCourses { get; init; }
    public int TotalFaculty { get; init; }
    public IReadOnlyList<RecentStudentDto> RecentStudents { get; init; } = [];
    public IReadOnlyList<AcademicActivityDto> RecentActivities { get; init; } = [];
}

public sealed class FacultyDashboardDto
{
    public string FacultyName { get; init; } = string.Empty;
    public int AssignedCourses { get; init; }
    public int TotalEnrolledStudents { get; init; }
    public int GradedStudents { get; init; }
    public int StudentsToGrade { get; init; }
    public IReadOnlyList<FacultyCourseDto> Courses { get; init; } = [];
    public IReadOnlyList<AcademicActivityDto> RecentActivities { get; init; } = [];
}

public sealed class StudentDashboardDto
{
    public string StudentCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Major { get; init; } = string.Empty;
    public int EnrollmentYear { get; init; }
    public string? CurrentSemester { get; init; }
    public double? CurrentGpa { get; init; }
    public int AccumulatedCredits { get; init; }
    public IReadOnlyList<StudentCourseDto> Courses { get; init; } = [];
    public IReadOnlyList<StudentResultDto> RecentResults { get; init; } = [];
}

public sealed record RecentStudentDto(string StudentCode, string FullName, string Major, DateTime RegisteredAt);

public sealed record AcademicActivityDto(
    string Title,
    string Description,
    DateTime OccurredAt,
    string Kind);

public sealed record FacultyCourseDto(
    int ClassSectionId,
    string CourseCode,
    string CourseName,
    string Semester,
    int EnrolledStudents,
    int GradedStudents);

public sealed record StudentCourseDto(
    string CourseCode,
    string CourseName,
    string Semester,
    string? Schedule,
    string Status);

public sealed record StudentResultDto(
    string CourseCode,
    string CourseName,
    string Semester,
    double? Score10,
    string? LetterGrade,
    DateTime PublishedAt);
