using System.ComponentModel.DataAnnotations;

namespace Student_Information_Management_System.Models;

public class CourseIndexViewModel
{
    public List<CourseRowViewModel> Courses { get; set; } = new();
}

public class CourseRowViewModel
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string? Description { get; set; }
}

public class SaveCourseViewModel
{
    public int Id { get; set; } // 0 = create

    [Required(ErrorMessage = "Enter a course code.")]
    [Display(Name = "Course code")]
    [StringLength(20)]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a course name.")]
    [Display(Name = "Course name")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the course credits.")]
    [Display(Name = "Credits")]
    [Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    public int Credits { get; set; } = 3;

    [Display(Name = "Description")]
    public string? Description { get; set; }
}
