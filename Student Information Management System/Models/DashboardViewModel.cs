using SIMS.Application.DTOs;

namespace Student_Information_Management_System.Models;

public sealed class DashboardViewModel
{
    public AdministratorDashboardDto? Administrator { get; init; }
    public FacultyDashboardDto? Faculty { get; init; }
    public StudentDashboardDto? Student { get; init; }
}
