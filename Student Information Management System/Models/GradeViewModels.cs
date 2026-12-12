using System.ComponentModel.DataAnnotations;

namespace Student_Information_Management_System.Models;

// Faculty class sections
public class MyClassesViewModel
{
    public List<ClassSectionRowViewModel> Classes { get; set; } = new();
}

// Enter or update grades for a class section
public class GradeSheetViewModel
{
    public int ClassSectionId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public List<GradeEntryViewModel> Entries { get; set; } = new();
}

public class GradeEntryViewModel
{
    public int EnrollmentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;

    [Display(Name = "Coursework")]
    [Range(0, 10, ErrorMessage = "Enter a score between 0 and 10.")]
    public double? ProcessScore { get; set; }

    [Display(Name = "Midterm")]
    [Range(0, 10, ErrorMessage = "Enter a score between 0 and 10.")]
    public double? MidtermScore { get; set; }

    [Display(Name = "Final")]
    [Range(0, 10, ErrorMessage = "Enter a score between 0 and 10.")]
    public double? FinalScore { get; set; }

    public double? TotalScore10 { get; set; }
    public double? Score4 { get; set; }
    public string? LetterGrade { get; set; }
}
