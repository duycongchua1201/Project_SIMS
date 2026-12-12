using System.ComponentModel.DataAnnotations;

namespace Student_Information_Management_System.Models;

// Paginated student list view model
public class StudentIndexViewModel
{
    public List<StudentRowViewModel> Students { get; set; } = new();
    public string? Search { get; set; }
    public string? Major { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}

public class StudentRowViewModel
{
    public int Id { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Major { get; set; } = string.Empty;
    public int EnrollmentYear { get; set; }
    public string? PhoneNumber { get; set; }
}

// Student creation view model (Administrator)
public class CreateStudentViewModel
{
    [Required(ErrorMessage = "Enter a student ID.")]
    [Display(Name = "Student ID")]
    [StringLength(20)]
    public string StudentCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a full name.")]
    [Display(Name = "Full name")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select a date of birth.")]
    [Display(Name = "Date of birth")]
    [DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; } = new DateTime(2000, 1, 1);

    [Required(ErrorMessage = "Select a gender.")]
    [Display(Name = "Gender")]
    public string Gender { get; set; } = "Male";

    [Display(Name = "Phone number")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a major.")]
    [Display(Name = "Major")]
    public string Major { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an enrollment year.")]
    [Display(Name = "Enrollment year")]
    [Range(2000, 2100, ErrorMessage = "Enter a valid year.")]
    public int EnrollmentYear { get; set; } = DateTime.Now.Year;
}

public sealed class StudentAccountCreatedViewModel
{
    public string Email { get; init; } = string.Empty;
    public string TemporaryPassword { get; init; } = string.Empty;
}

// Student editing view model (Administrator)
public class EditStudentViewModel
{
    public int Id { get; set; }

    [Display(Name = "Student ID")]
    public string StudentCode { get; set; } = string.Empty; // readonly

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty; // readonly

    [Required(ErrorMessage = "Enter a full name.")]
    [Display(Name = "Full name")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select a date of birth.")]
    [Display(Name = "Date of birth")]
    [DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [Required(ErrorMessage = "Select a gender.")]
    [Display(Name = "Gender")]
    public string Gender { get; set; } = "Male";

    [Display(Name = "Phone number")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Enter a major.")]
    [Display(Name = "Major")]
    public string Major { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Enrollment year")]
    [Range(2000, 2100)]
    public int EnrollmentYear { get; set; }
}

// Student transcript view model
public class TranscriptViewModel
{
    public int StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int TotalCredits { get; set; }
    public double Cpa { get; set; }
    public List<TranscriptItemViewModel> Items { get; set; } = new();
}

public class TranscriptItemViewModel
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string Semester { get; set; } = string.Empty;
    public double? TotalScore10 { get; set; }
    public double? Score4 { get; set; }
    public string? LetterGrade { get; set; }
}
