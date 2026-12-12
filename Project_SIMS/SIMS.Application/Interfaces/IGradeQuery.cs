using SIMS.Application.DTOs;
using SIMS.Application.Common;

namespace SIMS.Application.Interfaces;

public interface IGradeQuery
{
    Task<Result<GradebookDto>> GetGradebookAsync(string facultyUserId, Guid courseId);
    Task<Result<FacultyGradeDashboardDto>> GetDashboardAsync(string facultyUserId);
}
