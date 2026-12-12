using SIMS.Application.Common;
using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IStudentAccountCreationService
{
    Task<Result<CreatedStudentAccountDto>> CreateAsync(CreateStudentDto student);
}
