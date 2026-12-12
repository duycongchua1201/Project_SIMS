using SIMS.Application.Common;

namespace SIMS.Application.Interfaces;

public interface IGradeCommand
{
    Task<Result> SaveGradeAsync(string facultyUserId, Guid courseId, Guid studentId, Guid semesterId, double? grade);
}
