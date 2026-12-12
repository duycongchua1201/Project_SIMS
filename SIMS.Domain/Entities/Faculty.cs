namespace SIMS.Domain.Entities;

public class Faculty : BaseEntity
{
    public string FacultyCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;

    public ICollection<ClassSection> ClassSections { get; set; } = new List<ClassSection>();
}