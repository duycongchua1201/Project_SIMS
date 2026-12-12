namespace SIMS.Domain.Entities;

public class Course : BaseEntity
{
    public string CourseCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string? Description { get; set; }

    public ICollection<ClassSection> ClassSections { get; set; } = new List<ClassSection>();
}