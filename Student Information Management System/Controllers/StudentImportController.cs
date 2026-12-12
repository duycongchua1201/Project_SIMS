using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace Student_Information_Management_System.Controllers;

[Authorize(Roles = "Administrator")]
[RequestSizeLimit(5_500_000)]
[RequestFormLimits(MultipartBodyLengthLimit = 5_500_000)]
public sealed class StudentImportController : Controller
{
    private readonly IStudentCsvImportService _importService;
    private readonly IStudentService _studentService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<StudentImportController> _logger;
    private readonly IConfiguration _configuration;

    public StudentImportController(
        IStudentCsvImportService importService,
        IStudentService studentService,
        IWebHostEnvironment environment,
        ILogger<StudentImportController> logger,
        IConfiguration configuration)
    {
        _importService = importService;
        _studentService = studentService;
        _environment = environment;
        _logger = logger;
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Index() =>
        RedirectToAction("Index", "CsvData", new { entity = "students" });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(nameof(file), "Please select a non-empty CSV file.");
            return View();
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(file), "Chỉ chấp nhận tệp .csv.");
            return View();
        }

        if (file.Length > 5 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(file), "Tệp CSV không được vượt quá 5 MB.");
            return View();
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await _importService.ImportAsync(stream, cancellationToken);
            return View(result);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Student CSV import failed.");
            ModelState.AddModelError(string.Empty, "The import could not be completed.");
            return View();
        }
    }

    [HttpGet]
    public IActionResult Export() =>
        RedirectToAction("Export", "CsvData", new { entity = "students", all = true });

    [HttpGet]
    public async Task GenerateSample(CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            NotFound();
            return;
        }

        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = "attachment; filename=students-sample-10000.csv";
        var samplePassword = _configuration["DemoSeed:Student:Password"];
        if (string.IsNullOrWhiteSpace(samplePassword))
            throw new InvalidOperationException(
                "DemoSeed:Student:Password must be configured to generate the development sample.");

        await using var writer = new StreamWriter(Response.Body, new UTF8Encoding(false), leaveOpen: true);
        await writer.WriteLineAsync("StudentCode,FullName,DateOfBirth,Gender,PhoneNumber,Address,Email,Major,EnrollmentYear,Password");

        for (var i = 1; i <= 10_000; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var invalid = i % 1000 == 0;
            var code = invalid ? $"SAMPLE-{i - 1}" : $"SAMPLE-{i:D5}";
            var email = invalid ? "not-an-email" : $"sample{i}@example.com";
            await writer.WriteLineAsync($"{code},Sample Student {i},01/01/2000,Male,,Generated,{email},Software Engineering,2024,{Csv(samplePassword)}");
            if (i % 500 == 0) await writer.FlushAsync(cancellationToken);
        }
    }

    private static string Csv(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}
