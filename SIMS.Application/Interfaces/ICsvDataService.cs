using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface ICsvDataService
{
    Task<CsvPreviewResultDto> PreviewAsync(string entity, Stream input, CancellationToken cancellationToken);
    Task<CsvImportSummaryDto> ImportAsync(
        string entity,
        Stream input,
        string conflictResolution,
        string actor,
        string fileName,
        CancellationToken cancellationToken);
    Task WriteTemplateAsync(string entity, Stream output, CancellationToken cancellationToken);
    Task WriteExportAsync(
        string entity,
        CsvExportOptions options,
        Stream output,
        CancellationToken cancellationToken);
}
