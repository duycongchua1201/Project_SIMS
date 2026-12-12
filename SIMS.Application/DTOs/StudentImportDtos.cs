namespace SIMS.Application.DTOs;

public sealed class StudentImportRow
{
    public string StudentCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime DateOfBirth { get; init; }
    public string Gender { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    public string? Address { get; init; }
    public string Major { get; init; } = string.Empty;
    public int EnrollmentYear { get; init; }
    public string Password { get; init; } = string.Empty;
}

public sealed record StudentImportError(long LineNumber, string Reason);

public sealed class ImportResult
{
    public int TotalRows { get; set; }
    public int Imported { get; set; }
    public int Skipped { get; set; }
    public List<StudentImportError> Errors { get; } = new();
}