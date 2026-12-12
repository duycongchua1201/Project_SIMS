using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IStudentCsvImportService
{
    Task<ImportResult> ImportAsync(Stream csvStream, CancellationToken cancellationToken = default);
}