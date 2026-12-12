namespace SIMS.Domain.Entities;

public class ClassSection : BaseEntity
{
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; } = null!;

    public string Semester { get; set; } = string.Empty; // For example: "2026-1".
    public int MaxStudents { get; set; }
    public string? Schedule { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
