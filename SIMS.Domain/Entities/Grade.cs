namespace SIMS.Domain.Entities;

public class Grade : BaseEntity
{
    public int EnrollmentId { get; set; }
    public Enrollment Enrollment { get; set; } = null!;

    // Component score on a 10-point scale; null when not entered.
    public double? ProcessScore { get; set; }
    public double? MidtermScore { get; set; }
    public double? FinalScore { get; set; }

    // Final score, calculated and stored by the service.
    public double? TotalScore10 { get; set; }
    public double? Score4 { get; set; }
}
