namespace SIMS.Application.DTOs;

/// <summary>One CSV row and its validation result shown during import preview.</summary>
public sealed record CsvPreviewRowDto(
    int LineNumber,
    IReadOnlyDictionary<string, string> Values,
    bool IsValid,
    bool Exists,
    IReadOnlyList<string> Errors);

/// <summary>Validation summary returned before a CSV import is confirmed.</summary>
public sealed record CsvPreviewResultDto(
    string Entity,
    IReadOnlyList<string> Headers,
    int TotalRows,
    int ValidRows,
    int ErrorRows,
    int ExistingRows,
    IReadOnlyList<CsvPreviewRowDto> Rows);

/// <summary>Summary returned after importing valid CSV rows.</summary>
public sealed record CsvImportSummaryDto(
    int Added,
    int Updated,
    int Skipped,
    int ErrorCount,
    string? ErrorFileName,
    string? ErrorFileBase64);

/// <summary>Filters and access scope for a CSV export.</summary>
public sealed record CsvExportOptions(
    string? Search = null,
    string? Major = null,
    string? Semester = null,
    int? ClassSectionId = null,
    int? FacultyId = null,
    bool All = false);
