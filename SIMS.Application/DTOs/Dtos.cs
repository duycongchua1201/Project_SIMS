namespace SIMS.Application.DTOs;

public class StudentDto
{
    public int Id { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Major { get; set; } = string.Empty;
    public int EnrollmentYear { get; set; }
    public string UserId { get; set; } = string.Empty;
}

public class CreateStudentDto
{
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Major { get; set; } = string.Empty;
    public int EnrollmentYear { get; set; }
}

public class UpdateStudentDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string Major { get; set; } = string.Empty;
    public int EnrollmentYear { get; set; }
}

public class FacultyDto
{
    public int Id { get; set; }
    public string FacultyCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
}

public class CreateFacultyDto
{
    public string FacultyCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class UpdateFacultyDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
}

public class CourseDto
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string? Description { get; set; }
}

public class SaveCourseDto
{
    public int Id { get; set; } // Zero when creating a new record.
    public string CourseCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string? Description { get; set; }
}

public class ClassSectionDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int FacultyId { get; set; }
    public string FacultyName { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public int MaxStudents { get; set; }
    public int RegisteredCount { get; set; }
    public string? Schedule { get; set; }
    public bool IsFull => RegisteredCount >= MaxStudents;
    public bool IsRegistered { get; set; }
}

public class EnrollmentDto
{
    public int Id { get; set; }
    public int ClassSectionId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string Semester { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
}

public class GradeEntryDto
{
    public int EnrollmentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public double? ProcessScore { get; set; }
    public double? MidtermScore { get; set; }
    public double? FinalScore { get; set; }
    public double? TotalScore10 { get; set; }
    public double? Score4 { get; set; }
    public string? LetterGrade { get; set; }
}

public class UpdateGradeDto
{
    public int EnrollmentId { get; set; }
    public double? ProcessScore { get; set; }
    public double? MidtermScore { get; set; }
    public double? FinalScore { get; set; }
}

public class TranscriptItemDto
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string Semester { get; set; } = string.Empty;
    public double? TotalScore10 { get; set; }
    public double? Score4 { get; set; }
    public string? LetterGrade { get; set; }
}

public class StudentTranscriptDto
{
    public int StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public List<TranscriptItemDto> Items { get; set; } = new();
    public int TotalCredits { get; set; }   // Credits with recorded grades.
    public double Cpa { get; set; }
}
