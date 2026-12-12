namespace SIMS.Domain.Entities;

public enum EnrollmentStatus
{
    Registered = 0,
    Cancelled = 1,
    Completed = 2
}

public class Enrollment : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int ClassSectionId { get; set; }
    public ClassSection ClassSection { get; set; } = null!;

    public DateTime EnrolledAt { get; set; }
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Registered;

    public Grade? Grade { get; set; }
}