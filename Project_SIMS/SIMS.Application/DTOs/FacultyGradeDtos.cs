namespace SIMS.Application.DTOs;

public sealed class GradebookDto
{
    public Guid CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public int GradedCount { get; init; }
    public int StudentCount { get; init; }
    public IReadOnlyList<GradebookRowDto> Students { get; init; } = Array.Empty<GradebookRowDto>();
}

public sealed class GradebookRowDto
{
    public Guid EnrollmentId { get; init; }
    public Guid StudentId { get; init; }
    public Guid SemesterId { get; init; }
    public string StudentCode { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public double? Grade { get; init; }
    public bool IsGraded => Grade.HasValue;
}

public sealed class FacultyGradeDashboardDto
{
    public IReadOnlyList<FacultyCourseGradeDto> Courses { get; init; } = Array.Empty<FacultyCourseGradeDto>();
    public int AssignedCourseCount => Courses.Count;
    public int EnrolledStudentCount => Courses.Sum(course => course.EnrolledCount);
    public int GradedCount => Courses.Sum(course => course.GradedCount);
    public IReadOnlyList<GradeActivityDto> RecentActivity { get; init; } = Array.Empty<GradeActivityDto>();
}

public sealed class FacultyCourseGradeDto
{
    public Guid CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public int Credits { get; init; }
    public int EnrolledCount { get; init; }
    public int GradedCount { get; init; }
    public Guid? SemesterId { get; init; }
}

public sealed class GradeActivityDto
{
    public DateTime OccurredAt { get; init; }
    public string Description { get; init; } = string.Empty;
}
