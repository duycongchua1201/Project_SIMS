using System.Globalization;
using System.Net.Mail;
using CsvHelper;
using Microsoft.Extensions.Logging;
using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Interfaces;

namespace SIMS.Infrastructure;

public sealed class StudentCsvImportService : IStudentCsvImportService
{
    private static readonly string[] RequiredHeaders =
    [
        "StudentCode", "FullName", "DateOfBirth", "Gender", "PhoneNumber",
        "Address", "Email", "Major", "EnrollmentYear", "Password"
    ];

    private readonly IStudentService _studentService;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<StudentCsvImportService> _logger;

    public StudentCsvImportService(
        IStudentService studentService,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        ILogger<StudentCsvImportService> logger)
    {
        _studentService = studentService;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ImportResult> ImportAsync(Stream csvStream, CancellationToken cancellationToken = default)
    {
        var result = new ImportResult();
        var existingCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parsedRows = new List<(long LineNumber, StudentImportRow Row)>();
        var fileCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new List<PendingStudent>(1000);

        async Task FlushBatchAsync()
        {
            if (pending.Count == 0) return;

            var saveResult = await _studentService.CreateBatchAsync(
                pending.Select(item => (item.Dto, item.UserId)));
            if (saveResult.Succeeded)
            {
                result.Imported += pending.Count;
                foreach (var item in pending) existingCodes.Add(item.Dto.StudentCode);
            }
            else
            {
                foreach (var item in pending)
                {
                    await _identityService.DeleteUserAsync(item.UserId);
                    result.Skipped++;
                    result.Errors.Add(new StudentImportError(item.LineNumber, saveResult.Error ?? "The student batch could not be saved."));
                }
            }

            pending.Clear();
        }

        using var reader = new StreamReader(csvStream, leaveOpen: true);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        if (!await csv.ReadAsync())
        {
            result.Errors.Add(new StudentImportError(1, "The CSV file is empty."));
            return result;
        }

        csv.ReadHeader();
        var headers = csv.HeaderRecord ?? Array.Empty<string>();
        var missing = RequiredHeaders.Where(header => !headers.Contains(header, StringComparer.OrdinalIgnoreCase)).ToArray();
        if (missing.Length > 0)
        {
            result.Errors.Add(new StudentImportError(1, $"Missing required columns: {string.Join(", ", missing)}."));
            return result;
        }

        while (await csv.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (result.TotalRows >= 10_000)
            {
                result.TotalRows++;
                result.Skipped++;
                result.Errors.Add(new StudentImportError(
                    result.TotalRows + 1,
                    "Tệp CSV vượt quá giới hạn 10.000 dòng; chưa có dòng nào được nhập."));
                return result;
            }

            result.TotalRows++;
            var lineNumber = csv.Context.Parser?.Row ?? result.TotalRows + 1;

            try
            {
                parsedRows.Add((lineNumber, ParseRow(csv)));
            }
            catch (Exception ex) when (ex is FormatException or CsvHelperException or InvalidOperationException)
            {
                result.Skipped++;
                result.Errors.Add(new StudentImportError(lineNumber, "The row format is invalid."));
                _logger.LogWarning(ex, "Student CSV row {LineNumber} could not be imported.", lineNumber);
            }
        }

        var candidateCodes = parsedRows.Select(item => item.Row.StudentCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        foreach (var codeBatch in candidateCodes.Chunk(1000))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var matches = await _unitOfWork.Students.GetExistingStudentCodesAsync(codeBatch);
            existingCodes.UnionWith(matches);
        }

        foreach (var (lineNumber, row) in parsedRows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var error = Validate(row, existingCodes, fileCodes);
            if (error is not null)
            {
                result.Skipped++;
                result.Errors.Add(new StudentImportError(lineNumber, error));
                continue;
            }

            var identity = await _identityService.CreateUserAsync(row.Email, row.Password, "Student");
            if (!identity.Succeeded || identity.Data is null)
            {
                result.Skipped++;
                result.Errors.Add(new StudentImportError(lineNumber, identity.Error ?? "Unable to create the student account."));
                continue;
            }

            var dto = new CreateStudentDto
            {
                StudentCode = row.StudentCode,
                FullName = row.FullName,
                DateOfBirth = row.DateOfBirth,
                Gender = row.Gender,
                PhoneNumber = row.PhoneNumber,
                Address = row.Address,
                Email = row.Email,
                Major = row.Major,
                EnrollmentYear = row.EnrollmentYear
            };
            pending.Add(new PendingStudent(lineNumber, dto, identity.Data));
            if (pending.Count == 1000) await FlushBatchAsync();
        }

        await FlushBatchAsync();

        return result;
    }

    private sealed record PendingStudent(long LineNumber, CreateStudentDto Dto, string UserId);

    private static StudentImportRow ParseRow(CsvReader csv) => new()
    {
        StudentCode = Required(csv, "StudentCode"),
        FullName = Required(csv, "FullName"),
        DateOfBirth = DateTime.ParseExact(
            Required(csv, "DateOfBirth"),
            new[] { "MM/dd/yyyy", "yyyy-MM-dd" },
            CultureInfo.InvariantCulture,
            DateTimeStyles.None),
        Gender = Required(csv, "Gender"),
        PhoneNumber = Optional(csv, "PhoneNumber"),
        Address = Optional(csv, "Address"),
        Email = Required(csv, "Email"),
        Major = Required(csv, "Major"),
        EnrollmentYear = int.Parse(Required(csv, "EnrollmentYear"), CultureInfo.InvariantCulture),
        Password = Required(csv, "Password")
    };

    private static string Required(CsvReader csv, string name) =>
        csv.GetField(name)?.Trim() ?? throw new FormatException($"Missing {name}.");

    private static string? Optional(CsvReader csv, string name) =>
        string.IsNullOrWhiteSpace(csv.GetField(name)) ? null : csv.GetField(name)!.Trim();

    private static string? Validate(StudentImportRow row, ISet<string> existingCodes, ISet<string> fileCodes)
    {
        if (string.IsNullOrWhiteSpace(row.StudentCode) || string.IsNullOrWhiteSpace(row.FullName) ||
            string.IsNullOrWhiteSpace(row.Email) || string.IsNullOrWhiteSpace(row.Major) ||
            string.IsNullOrWhiteSpace(row.Password))
            return "Required fields are missing.";
        if (!MailAddress.TryCreate(row.Email, out _)) return "Email format is invalid.";
        if (row.DateOfBirth == default) return "DateOfBirth is invalid.";
        if (row.EnrollmentYear is < 2000 or > 2100) return "EnrollmentYear must be between 2000 and 2100.";
        if (existingCodes.Contains(row.StudentCode)) return "StudentCode already exists in the database.";
        if (!fileCodes.Add(row.StudentCode)) return "StudentCode is duplicated in the file.";
        return null;
    }
}
