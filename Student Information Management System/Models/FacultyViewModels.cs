using System.ComponentModel.DataAnnotations;

namespace Student_Information_Management_System.Models;

public class FacultyIndexViewModel
{
    public List<FacultyRowViewModel> Faculties { get; set; } = new();
}

public class FacultyRowViewModel
{
    public int Id { get; set; }
    public string FacultyCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class CreateFacultyViewModel
{
    [Required(ErrorMessage = "Enter a faculty ID.")]
    [Display(Name = "Faculty ID")]
    [StringLength(20)]
    public string FacultyCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a full name.")]
    [Display(Name = "Full name")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a department.")]
    [Display(Name = "Department")]
    [StringLength(100)]
    public string Department { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a password.")]
    [Display(Name = "Password")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "The password must be at least 6 characters long.")]
    public string Password { get; set; } = string.Empty;
}

public class EditFacultyViewModel
{
    public int Id { get; set; }

    [Display(Name = "Faculty ID")]
    public string FacultyCode { get; set; } = string.Empty; // readonly

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty; // readonly

    [Required(ErrorMessage = "Enter a full name.")]
    [Display(Name = "Full name")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a department.")]
    [Display(Name = "Department")]
    [StringLength(100)]
    public string Department { get; set; } = string.Empty;
}
