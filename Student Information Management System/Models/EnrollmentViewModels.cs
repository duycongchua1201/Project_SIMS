namespace Student_Information_Management_System.Models;

// Class sections available for student enrollment.
public class BrowseClassSectionsViewModel
{
    public List<ClassSectionRowViewModel> Sections { get; set; } = new();
    public string? SemesterFilter { get; set; }
    public List<string> AvailableSemesters { get; set; } = new();
}

public class ClassSectionRowViewModel
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string FacultyName { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public string? Schedule { get; set; }
    public int RegisteredCount { get; set; }
    public int MaxStudents { get; set; }
    public bool IsFull { get; set; }
    public bool IsRegistered { get; set; }
}

// A student's enrollments.
public class MyEnrollmentsViewModel
{
    public List<EnrollmentRowViewModel> Enrollments { get; set; } = new();
}

public class EnrollmentRowViewModel
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string Semester { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
}
