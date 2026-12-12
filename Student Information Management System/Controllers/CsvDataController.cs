using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace Student_Information_Management_System.Controllers;

[Authorize]
public sealed class CsvDataController : Controller
{
    private const long MaximumUploadBytes = 5 * 1024 * 1024;
    private const long MaximumRequestBytes = MaximumUploadBytes + 256 * 1024;

    private readonly ICsvDataService _csvDataService;
    private readonly IFacultyService _facultyService;
    private readonly ILogger<CsvDataController> _logger;

    public CsvDataController(
        ICsvDataService csvDataService,
        IFacultyService facultyService,
        ILogger<CsvDataController> logger)
    {
        _csvDataService = csvDataService;
        _facultyService = facultyService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator")]
    public IActionResult Index(string entity = "students")
    {
        ViewBag.Entity = entity;
        return View();
    }

    [HttpGet]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Template(string entity, CancellationToken cancellationToken)
    {
        var canonicalEntity = CanonicalEntity(entity);
        if (canonicalEntity is null)
            return BadRequest(new { message = "Loại dữ liệu CSV không hợp lệ." });

        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers["Content-Disposition"] = $"attachment; filename=\"{canonicalEntity}-template.csv\"";
        await _csvDataService.WriteTemplateAsync(canonicalEntity, Response.Body, cancellationToken);
        return new EmptyResult();
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximumRequestBytes)]
    public async Task<IActionResult> Preview(
        string? entity,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var validation = ValidateFile(file);
        if (validation is not null)
            return BadRequest(new { message = validation });
        var canonicalEntity = CanonicalEntity(entity);
        if (canonicalEntity is null)
            return BadRequest(new { message = "Loại dữ liệu CSV không hợp lệ." });

        try
        {
            await using var stream = file!.OpenReadStream();
            var result = await _csvDataService.PreviewAsync(canonicalEntity, stream, cancellationToken);
            return Json(result);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximumRequestBytes)]
    public async Task<IActionResult> Import(
        string? entity,
        string conflictResolution,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name ?? "unknown";
        var validation = ValidateFile(file);
        if (validation is not null)
        {
            _logger.LogWarning(
                "CSV import rejected at {RejectedAtUtc} by {Actor}, file={FileName}: {Reason}.",
                DateTimeOffset.UtcNow,
                actor,
                Path.GetFileName(file?.FileName ?? string.Empty),
                validation);
            return BadRequest(new { message = validation });
        }
        var canonicalEntity = CanonicalEntity(entity);
        if (canonicalEntity is null)
        {
            _logger.LogWarning(
                "CSV import rejected at {RejectedAtUtc} by {Actor}, file={FileName}: invalid entity {Entity}.",
                DateTimeOffset.UtcNow,
                actor,
                Path.GetFileName(file!.FileName),
                entity);
            return BadRequest(new { message = "Loại dữ liệu CSV không hợp lệ." });
        }

        try
        {
            await using var stream = file!.OpenReadStream();
            var result = await _csvDataService.ImportAsync(
                canonicalEntity,
                stream,
                conflictResolution,
                actor,
                file.FileName,
                cancellationToken);
            return Json(result);
        }
        catch (InvalidDataException ex)
        {
            _logger.LogWarning(
                "CSV import rejected at {RejectedAtUtc} by {Actor}, file={FileName}, entity={Entity}: {Reason}.",
                DateTimeOffset.UtcNow,
                actor,
                Path.GetFileName(file!.FileName),
                canonicalEntity,
                ex.Message);
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Export(
        string? entity,
        string? search,
        string? major,
        string? semester,
        int? classSectionId,
        bool all = false,
        CancellationToken cancellationToken = default)
    {
        var canonicalEntity = CanonicalEntity(entity);
        if (canonicalEntity is null)
            return BadRequest("Loại dữ liệu CSV không hợp lệ.");

        var options = new CsvExportOptions(
            search,
            major,
            semester,
            classSectionId,
            All: all);

        if (canonicalEntity is "students" or "courses")
        {
            if (!User.IsInRole("Administrator"))
                return Forbid();
        }
        else if (canonicalEntity == "class-sections")
        {
            if (User.IsInRole("Administrator"))
            {
                options = options with { All = all };
            }
            else if (User.IsInRole("Faculty"))
            {
                var faculty = await GetCurrentFacultyAsync();
                if (faculty is null) return Forbid();
                options = options with { FacultyId = faculty.Id };
            }
            else if (!User.IsInRole("Student"))
            {
                return Forbid();
            }
        }
        else if (canonicalEntity == "grades")
        {
            if (!User.IsInRole("Faculty") || !classSectionId.HasValue)
                return Forbid();
            var faculty = await GetCurrentFacultyAsync();
            if (faculty is null) return Forbid();
            var assignedSections = await _facultyService.GetMyClassesAsync(faculty.Id);
            if (!assignedSections.Any(section => section.Id == classSectionId.Value))
                return Forbid();
            options = options with { FacultyId = faculty.Id };
        }
        else
        {
            return BadRequest("Loại dữ liệu CSV không hợp lệ.");
        }

        var fileName = $"{canonicalEntity}_{DateTime.Now:yyyyMMdd-HHmm}.csv";
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileName}\"";
        await _csvDataService.WriteExportAsync(canonicalEntity, options, Response.Body, cancellationToken);
        return new EmptyResult();
    }

    private async Task<SIMS.Application.DTOs.FacultyDto?> GetCurrentFacultyAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null ? null : await _facultyService.GetByUserIdAsync(userId);
    }

    private string? ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return "Chọn tệp CSV không rỗng.";
        if (!string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
            return "Chỉ chấp nhận tệp có phần mở rộng .csv.";
        if (file.Length > MaximumUploadBytes)
            return "Tệp CSV không được vượt quá 5 MB.";
        return null;
    }

    private static string? CanonicalEntity(string? entity) =>
        entity?.Trim().ToLowerInvariant() switch
        {
            "students" => "students",
            "courses" => "courses",
            "class-sections" => "class-sections",
            "grades" => "grades",
            _ => null
        };
}
