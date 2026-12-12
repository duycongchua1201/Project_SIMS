using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.ComponentModel.DataAnnotations;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Persistence.Identity;

namespace SIMS.Infrastructure;

public sealed class CsvDataService : ICsvDataService
{
    private const int MaximumRows = 10_000;
    private const int BatchSize = 500;
    private const int PreviewRows = 100;
    private const string PasswordHeader = "Password";

    private static readonly IReadOnlyDictionary<string, CsvSchema> Schemas =
        new Dictionary<string, CsvSchema>(StringComparer.OrdinalIgnoreCase)
        {
            ["students"] = new(
                "students",
                "students",
                ["StudentCode", "FullName", "DateOfBirth", "Gender", "PhoneNumber", "Address", "Email", "Major", "EnrollmentYear", PasswordHeader],
                ["StudentCode", "FullName", "DateOfBirth", "Gender", "Email", "Major", "EnrollmentYear", PasswordHeader],
                [
                    ["ST-CSV-001", "Nguyễn Văn An", "01/02/2005", "Nam", "", "Hà Nội", "an@example.com", "Công nghệ thông tin", "2025", ""],
                    ["ST-CSV-002", "Trần Thị Bình", "2005-03-04", "Nữ", "0901234567", "Đà Nẵng", "binh@example.com", "Kinh doanh", "2025", ""]
                ]),
            ["courses"] = new(
                "courses",
                "courses",
                ["CourseCode", "Name", "Credits", "Description"],
                ["CourseCode", "Name", "Credits"],
                [
                    ["CSV101", "Môn học mẫu", "3", "Mô tả môn học"],
                    ["CSV102", "Môn học ví dụ", "2", ""]
                ]),
            ["class-sections"] = new(
                "class-sections",
                "class-sections",
                ["CourseCode", "FacultyCode", "Semester", "MaxStudents", "Schedule"],
                ["CourseCode", "FacultyCode", "Semester", "MaxStudents"],
                [
                    ["COURSE-001", "FAC-001", "2026-1", "40", "Thứ 2, 07:30"],
                    ["COURSE-002", "FAC-002", "2026-1", "35", "Thứ 4, 13:30"]
                ]),
            ["grades"] = new(
                "grades",
                "grades",
                ["StudentCode", "CourseCode", "FacultyCode", "Semester", "Schedule", "ProcessScore", "MidtermScore", "FinalScore", "TotalScore10", "Score4"],
                ["StudentCode", "CourseCode", "FacultyCode", "Semester"],
                [
                    ["ST-CSV-001", "COURSE-001", "FAC-001", "2026-1", "Thứ 2, 07:30", "8", "8.5", "9", "8.6", "4"],
                    ["ST-CSV-002", "COURSE-002", "FAC-002", "2026-1", "Thứ 4, 13:30", "7", "8", "8.5", "8", "3.5"]
                ])
        };

    private readonly ApplicationDbContext _db;
    private readonly IIdentityService _identityService;
    private readonly ILogger<CsvDataService> _logger;

    public CsvDataService(
        ApplicationDbContext db,
        IIdentityService identityService,
        ILogger<CsvDataService> logger)
    {
        _db = db;
        _identityService = identityService;
        _logger = logger;
    }

    public async Task<CsvPreviewResultDto> PreviewAsync(
        string entity,
        Stream input,
        CancellationToken cancellationToken)
    {
        var schema = GetSchema(entity);
        var rows = await ValidateAsync(schema, input, cancellationToken);
        return BuildPreview(schema, rows);
    }

    public async Task<CsvImportSummaryDto> ImportAsync(
        string entity,
        Stream input,
        string conflictResolution,
        string actor,
        string fileName,
        CancellationToken cancellationToken)
    {
        var schema = GetSchema(entity);
        var resolution = ParseConflictResolution(conflictResolution);
        var rows = await ValidateAsync(schema, input, cancellationToken);
        var added = 0;
        var updated = 0;
        var skipped = 0;
        var actions = new List<CsvRow>();

        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (row.Errors.Count > 0)
                continue;

            if (row.Exists)
            {
                if (resolution == ConflictResolution.Skip)
                {
                    skipped++;
                    continue;
                }

                if (resolution == ConflictResolution.Error)
                {
                    row.Errors.Add("Bản ghi đã tồn tại trong hệ thống.");
                    continue;
                }

            }

            actions.Add(row);
        }

        if (actions.Count > 0)
        {
            var successfulAdds = 0;
            var successfulUpdates = 0;
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                foreach (var batch in actions.Chunk(BatchSize))
                {
                    foreach (var row in batch)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        await ApplyAsync(schema, row, cancellationToken);
                        if (row.Errors.Count == 0)
                        {
                            if (row.Exists) successfulUpdates++;
                            else successfulAdds++;
                        }
                    }

                    await _db.SaveChangesAsync(cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
                added = successfulAdds;
                updated = successfulUpdates;
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(ex, "CSV import database batch failed for {Entity} by {Actor}.", schema.Slug, actor);
                added = 0;
                updated = 0;
                foreach (var row in actions)
                    row.Errors.Add("Không thể lưu dữ liệu; giao dịch đã được hoàn tác.");
            }
        }

        var errors = rows.Where(row => row.Errors.Count > 0).ToList();
        var errorCsv = errors.Count == 0 ? null : await BuildErrorCsvAsync(schema, rows, cancellationToken);
        var errorCount = errors.Count;

        _logger.LogInformation(
            "CSV import completed at {CompletedAtUtc} by {Actor}: entity={Entity}, file={FileName}, rows={RowCount}, added={Added}, updated={Updated}, skipped={Skipped}, errors={Errors}.",
            DateTimeOffset.UtcNow,
            actor,
            schema.Slug,
            Path.GetFileName(fileName),
            rows.Count,
            added,
            updated,
            skipped,
            errorCount);

        return new CsvImportSummaryDto(
            added,
            updated,
            skipped,
            errorCount,
            errorCsv is null ? null : $"{schema.FileName}-errors.csv",
            errorCsv);
    }

    public async Task WriteTemplateAsync(
        string entity,
        Stream output,
        CancellationToken cancellationToken)
    {
        var schema = GetSchema(entity);
        await using var writer = CreateWriter(output);
        using var csv = new CsvWriter(writer, CreateCsvConfiguration());
        WriteHeader(csv, schema.Headers);
        foreach (var example in schema.Examples)
            WriteRecord(csv, example);
        await csv.FlushAsync();
        await writer.FlushAsync(cancellationToken);
    }

    public async Task WriteExportAsync(
        string entity,
        CsvExportOptions options,
        Stream output,
        CancellationToken cancellationToken)
    {
        var schema = GetSchema(entity);
        await using var writer = CreateWriter(output);
        using var csv = new CsvWriter(writer, CreateCsvConfiguration());
        WriteHeader(csv, schema.Headers);

        switch (schema.Slug)
        {
            case "students":
                await WriteStudentsAsync(csv, options, cancellationToken);
                break;
            case "courses":
                await WriteCoursesAsync(csv, cancellationToken);
                break;
            case "class-sections":
                await WriteClassSectionsAsync(csv, options, cancellationToken);
                break;
            case "grades":
                await WriteGradesAsync(csv, options, cancellationToken);
                break;
            default:
                throw new InvalidDataException("Không hỗ trợ xuất loại dữ liệu này.");
        }

        await csv.FlushAsync();
        await writer.FlushAsync(cancellationToken);
    }

    private async Task<List<CsvRow>> ValidateAsync(
        CsvSchema schema,
        Stream input,
        CancellationToken cancellationToken)
    {
        var parsed = await ParseCsvAsync(schema, input, cancellationToken);
        await ResolveExistingRowsAsync(schema, parsed.Rows, cancellationToken);
        MarkDuplicateRows(schema, parsed.Rows);
        return parsed.Rows;
    }

    private static async Task<ParsedCsv> ParseCsvAsync(
        CsvSchema schema,
        Stream input,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(input, new UTF8Encoding(false, true), true, 4096, leaveOpen: true);
        using var csv = new CsvReader(reader, CreateCsvConfiguration());
        try
        {
            if (!await csv.ReadAsync())
                throw new InvalidDataException("Tệp CSV rỗng.");

            csv.ReadHeader();
            var headers = csv.HeaderRecord?.Select(header => header.Trim()).ToArray() ?? [];
            if (headers.Length == 0 || headers.All(string.IsNullOrWhiteSpace))
                throw new InvalidDataException("Tệp CSV không có dòng tiêu đề.");

            var normalizedHeaders = headers.Select(NormalizeHeader).ToArray();
            if (normalizedHeaders.Distinct(StringComparer.OrdinalIgnoreCase).Count() != normalizedHeaders.Length)
                throw new InvalidDataException("Tệp CSV có tên cột bị trùng sau khi bỏ khoảng trắng.");

            var indexByHeader = normalizedHeaders
                .Select((header, index) => (header, index))
                .ToDictionary(item => item.header, item => item.index, StringComparer.OrdinalIgnoreCase);
            var missing = schema.RequiredHeaders
                .Where(header => !indexByHeader.ContainsKey(NormalizeHeader(header)))
                .ToArray();
            if (missing.Length > 0)
                throw new InvalidDataException($"Thiếu cột bắt buộc: {string.Join(", ", missing)}.");

            var rows = new List<CsvRow>();
            while (await csv.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (rows.Count >= MaximumRows)
                    throw new InvalidDataException("Tệp CSV vượt quá giới hạn 10.000 dòng dữ liệu.");

                var rawValues = Enumerable.Range(0, headers.Length)
                    .Select(index => csv.GetField(index) ?? string.Empty)
                    .ToArray();
                var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var header in schema.Headers)
                {
                    values[header] = indexByHeader.TryGetValue(NormalizeHeader(header), out var index)
                        ? rawValues[index].Trim()
                        : string.Empty;
                }

                var row = new CsvRow(rows.Count + 2, headers, rawValues, values);
                ParseTypedRow(schema, row);
                rows.Add(row);
            }

            if (rows.Count == 0)
                throw new InvalidDataException("Tệp CSV chưa có dòng dữ liệu.");

            return new ParsedCsv(headers, rows);
        }
        catch (CsvHelperException ex)
        {
            throw new InvalidDataException("Không thể đọc cấu trúc CSV. Hãy kiểm tra dấu ngoặc kép và dấu phân cách.", ex);
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException("Tệp phải được mã hóa UTF-8.", ex);
        }
    }

    private static void ParseTypedRow(CsvSchema schema, CsvRow row)
    {
        switch (schema.Slug)
        {
            case "students":
                row.Data = ParseStudent(row);
                break;
            case "courses":
                row.Data = ParseCourse(row);
                break;
            case "class-sections":
                row.Data = ParseClassSection(row);
                break;
            case "grades":
                row.Data = ParseGrade(row);
                break;
        }
    }

    private static StudentData ParseStudent(CsvRow row)
    {
        var code = Required(row, "StudentCode");
        var name = Required(row, "FullName");
        var dateText = Required(row, "DateOfBirth");
        DateTime? date = null;
        if (!DateTime.TryParseExact(
                dateText,
                ["dd/MM/yyyy", "yyyy-MM-dd", "MM/dd/yyyy"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
            AddError(row, "DateOfBirth", "ngày phải theo định dạng dd/MM/yyyy hoặc yyyy-MM-dd.");
        else
            date = parsedDate;

        var gender = Required(row, "Gender");
        var phone = Optional(row, "PhoneNumber");
        var address = Optional(row, "Address");
        var email = Required(row, "Email");
        var major = Required(row, "Major");
        var year = ParseInteger(row, "EnrollmentYear", required: true);
        var password = Optional(row, PasswordHeader) ?? string.Empty;

        if (code.Length > 20) AddError(row, "StudentCode", "tối đa 20 ký tự.");
        if (name.Length > 150) AddError(row, "FullName", "tối đa 150 ký tự.");
        if (gender.Length > 10) AddError(row, "Gender", "tối đa 10 ký tự.");
        if (phone?.Length > 20) AddError(row, "PhoneNumber", "tối đa 20 ký tự.");
        if (phone is not null && !new PhoneAttribute().IsValid(phone))
            AddError(row, "PhoneNumber", "sai định dạng.");
        if (address?.Length > 250) AddError(row, "Address", "tối đa 250 ký tự.");
        if (email.Length > 150 || !MailAddress.TryCreate(email, out _))
            AddError(row, "Email", "sai định dạng hoặc vượt quá 150 ký tự.");
        if (major.Length > 100) AddError(row, "Major", "tối đa 100 ký tự.");
        if (year is < 2000 or > 2100) AddError(row, "EnrollmentYear", "phải nằm trong khoảng 2000–2100.");

        return new StudentData(code, name, date, gender, phone, address, email, major, year, password);
    }

    private static CourseData ParseCourse(CsvRow row)
    {
        var code = Required(row, "CourseCode");
        var name = Required(row, "Name");
        var credits = ParseInteger(row, "Credits", required: true);
        var description = Optional(row, "Description");
        if (code.Length > 20) AddError(row, "CourseCode", "tối đa 20 ký tự.");
        if (name.Length > 150) AddError(row, "Name", "tối đa 150 ký tự.");
        if (credits is <= 0) AddError(row, "Credits", "phải lớn hơn 0.");
        if (description?.Length > 500) AddError(row, "Description", "tối đa 500 ký tự.");
        return new CourseData(code, name, credits, description);
    }

    private static ClassSectionData ParseClassSection(CsvRow row)
    {
        var courseCode = Required(row, "CourseCode");
        var facultyCode = Required(row, "FacultyCode");
        var semester = Required(row, "Semester");
        var maxStudents = ParseInteger(row, "MaxStudents", required: true);
        var schedule = Optional(row, "Schedule");
        if (semester.Length > 20) AddError(row, "Semester", "tối đa 20 ký tự.");
        if (schedule?.Length > 100) AddError(row, "Schedule", "tối đa 100 ký tự.");
        if (maxStudents is <= 0) AddError(row, "MaxStudents", "phải lớn hơn 0.");
        return new ClassSectionData(courseCode, facultyCode, semester, maxStudents, schedule);
    }

    private static GradeData ParseGrade(CsvRow row)
    {
        var studentCode = Required(row, "StudentCode");
        var courseCode = Required(row, "CourseCode");
        var facultyCode = Required(row, "FacultyCode");
        var semester = Required(row, "Semester");
        var schedule = Optional(row, "Schedule");
        var process = ParseScore(row, "ProcessScore");
        var midterm = ParseScore(row, "MidtermScore");
        var final = ParseScore(row, "FinalScore");
        var total = ParseScore(row, "TotalScore10");
        var score4 = ParseScore(row, "Score4");
        if (semester.Length > 20) AddError(row, "Semester", "tối đa 20 ký tự.");
        if (schedule?.Length > 100) AddError(row, "Schedule", "tối đa 100 ký tự.");

        var calculated = process.HasValue && midterm.HasValue && final.HasValue
            ? GradeCalculator.CalculateTotal(process, midterm, final)
            : null;
        if (total.HasValue && calculated.HasValue && Math.Abs(total.Value - calculated.Value) > 0.1)
            AddError(row, "TotalScore10", "không khớp với điểm thành phần.");
        if (score4.HasValue && calculated.HasValue && Math.Abs(score4.Value - GradeCalculator.ToScale4(calculated.Value)) > 0.01)
            AddError(row, "Score4", "không khớp với điểm tổng kết.");

        return new GradeData(studentCode, courseCode, facultyCode, semester, schedule, process, midterm, final);
    }

    private async Task ResolveExistingRowsAsync(
        CsvSchema schema,
        List<CsvRow> rows,
        CancellationToken cancellationToken)
    {
        switch (schema.Slug)
        {
            case "students":
                await ResolveStudentsAsync(rows, cancellationToken);
                break;
            case "courses":
                await ResolveCoursesAsync(rows, cancellationToken);
                break;
            case "class-sections":
                await ResolveClassSectionsAsync(rows, cancellationToken);
                break;
            case "grades":
                await ResolveGradesAsync(rows, cancellationToken);
                break;
        }
    }

    private async Task ResolveStudentsAsync(List<CsvRow> rows, CancellationToken cancellationToken)
    {
        var studentRows = rows.Where(row => row.Data is StudentData).ToList();
        var codes = studentRows.Select(row => ((StudentData)row.Data!).StudentCode)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var emails = studentRows.Select(row => ((StudentData)row.Data!).Email.ToUpperInvariant())
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var students = await _db.Students.AsNoTracking()
            .Where(student => codes.Contains(student.StudentCode))
            .ToListAsync(cancellationToken);
        var byCode = students.ToDictionary(student => student.StudentCode, StringComparer.OrdinalIgnoreCase);
        var existingEmails = await _db.Users.AsNoTracking()
            .Where(user => user.NormalizedEmail != null && emails.Contains(user.NormalizedEmail))
            .Select(user => user.NormalizedEmail!)
            .ToListAsync(cancellationToken);
        var emailSet = existingEmails.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fileEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in studentRows)
        {
            var data = (StudentData)row.Data!;
            if (!fileEmails.Add(data.Email))
                AddError(row, "Email", "bị trùng trong tệp CSV.");

            if (byCode.TryGetValue(data.StudentCode, out var existing))
            {
                row.Exists = true;
                row.Existing = existing;
                if (!string.Equals(data.Email, existing.Email, StringComparison.OrdinalIgnoreCase))
                    AddError(row, "Email", "không thể thay đổi email của tài khoản hiện có.");
            }
            else if (emailSet.Contains(data.Email.ToUpperInvariant()))
            {
                AddError(row, "Email", "đã được tài khoản khác sử dụng.");
            }

            if (!row.Exists && string.IsNullOrWhiteSpace(data.Password))
                AddError(row, PasswordHeader, "bắt buộc với sinh viên mới.");
        }
    }

    private async Task ResolveCoursesAsync(List<CsvRow> rows, CancellationToken cancellationToken)
    {
        var courseRows = rows.Where(row => row.Data is CourseData).ToList();
        var codes = courseRows.Select(row => ((CourseData)row.Data!).CourseCode)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var courses = await _db.Courses.AsNoTracking()
            .Where(course => codes.Contains(course.CourseCode))
            .ToListAsync(cancellationToken);
        var byCode = courses.ToDictionary(course => course.CourseCode, StringComparer.OrdinalIgnoreCase);
        foreach (var row in courseRows)
        {
            var code = ((CourseData)row.Data!).CourseCode;
            if (byCode.TryGetValue(code, out var existing))
            {
                row.Exists = true;
                row.Existing = existing;
            }
        }
    }

    private async Task ResolveClassSectionsAsync(List<CsvRow> rows, CancellationToken cancellationToken)
    {
        var classRows = rows.Where(row => row.Data is ClassSectionData).ToList();
        var courseCodes = classRows.Select(row => ((ClassSectionData)row.Data!).CourseCode)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var facultyCodes = classRows.Select(row => ((ClassSectionData)row.Data!).FacultyCode)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var semesters = classRows.Select(row => ((ClassSectionData)row.Data!).Semester)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var courses = await _db.Courses.AsNoTracking()
            .Where(course => courseCodes.Contains(course.CourseCode))
            .ToListAsync(cancellationToken);
        var faculties = await _db.Faculties.AsNoTracking()
            .Where(faculty => facultyCodes.Contains(faculty.FacultyCode))
            .ToListAsync(cancellationToken);
        var courseByCode = courses.ToDictionary(course => course.CourseCode, StringComparer.OrdinalIgnoreCase);
        var facultyByCode = faculties.ToDictionary(faculty => faculty.FacultyCode, StringComparer.OrdinalIgnoreCase);
        var sections = await _db.ClassSections.AsNoTracking()
            .Include(section => section.Course)
            .Include(section => section.Faculty)
            .Where(section =>
                courseCodes.Contains(section.Course.CourseCode) &&
                facultyCodes.Contains(section.Faculty.FacultyCode) &&
                semesters.Contains(section.Semester))
            .ToListAsync(cancellationToken);
        var sectionGroups = sections.GroupBy(section => MakeClassKey(
                section.Course.CourseCode,
                section.Faculty.FacultyCode,
                section.Semester,
                section.Schedule))
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);

        foreach (var row in classRows)
        {
            var data = (ClassSectionData)row.Data!;
            if (!courseByCode.ContainsKey(data.CourseCode))
                AddError(row, "CourseCode", "không tồn tại trong hệ thống.");
            if (!facultyByCode.ContainsKey(data.FacultyCode))
                AddError(row, "FacultyCode", "không tồn tại trong hệ thống.");

            if (!sectionGroups.TryGetValue(MakeClassKey(data.CourseCode, data.FacultyCode, data.Semester, data.Schedule), out var matches))
                continue;
            if (matches.Count > 1)
            {
                AddError(row, "CourseCode", "khóa lớp bị trùng trong hệ thống; cần xử lý thủ công.");
                continue;
            }

            row.Exists = true;
            row.Existing = matches[0];
        }

        var sectionIds = classRows.Where(row => row.Existing is ClassSection)
            .Select(row => ((ClassSection)row.Existing!).Id).Distinct().ToArray();
        if (sectionIds.Length > 0)
        {
            var registeredCounts = await _db.Enrollments
                .Where(enrollment => sectionIds.Contains(enrollment.ClassSectionId) &&
                                     enrollment.Status == EnrollmentStatus.Registered)
                .GroupBy(enrollment => enrollment.ClassSectionId)
                .Select(group => new { ClassSectionId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.ClassSectionId, item => item.Count, cancellationToken);
            foreach (var row in classRows.Where(row => row.Existing is ClassSection))
            {
                var existing = (ClassSection)row.Existing!;
                var capacity = ((ClassSectionData)row.Data!).MaxStudents;
                if (capacity.HasValue && capacity.Value < registeredCounts.GetValueOrDefault(existing.Id))
                    AddError(row, "MaxStudents", "không được nhỏ hơn số sinh viên đang đăng ký.");
            }
        }
    }

    private async Task ResolveGradesAsync(List<CsvRow> rows, CancellationToken cancellationToken)
    {
        var gradeRows = rows.Where(row => row.Data is GradeData).ToList();
        var studentCodes = gradeRows.Select(row => ((GradeData)row.Data!).StudentCode)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var courseCodes = gradeRows.Select(row => ((GradeData)row.Data!).CourseCode)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var facultyCodes = gradeRows.Select(row => ((GradeData)row.Data!).FacultyCode)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var semesters = gradeRows.Select(row => ((GradeData)row.Data!).Semester)
            .Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var enrollments = await _db.Enrollments
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Grade)
            .Include(enrollment => enrollment.ClassSection).ThenInclude(section => section.Course)
            .Include(enrollment => enrollment.ClassSection).ThenInclude(section => section.Faculty)
            .Where(enrollment =>
                enrollment.Status != EnrollmentStatus.Cancelled &&
                studentCodes.Contains(enrollment.Student.StudentCode) &&
                courseCodes.Contains(enrollment.ClassSection.Course.CourseCode) &&
                facultyCodes.Contains(enrollment.ClassSection.Faculty.FacultyCode) &&
                semesters.Contains(enrollment.ClassSection.Semester))
            .ToListAsync(cancellationToken);
        var byKey = enrollments.GroupBy(enrollment => MakeGradeKey(
                enrollment.Student.StudentCode,
                enrollment.ClassSection.Course.CourseCode,
                enrollment.ClassSection.Faculty.FacultyCode,
                enrollment.ClassSection.Semester,
                enrollment.ClassSection.Schedule))
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);

        foreach (var row in gradeRows)
        {
            var data = (GradeData)row.Data!;
            var key = MakeGradeKey(data.StudentCode, data.CourseCode, data.FacultyCode, data.Semester, data.Schedule);
            if (!byKey.TryGetValue(key, out var matches))
            {
                AddError(row, "StudentCode", "không tìm thấy đăng ký phù hợp với sinh viên và lớp đã chọn.");
                continue;
            }

            if (matches.Count > 1)
            {
                AddError(row, "StudentCode", "khóa điểm không duy nhất trong hệ thống.");
                continue;
            }

            row.ExistingEnrollment = matches[0];
            row.Exists = matches[0].Grade is not null;
            row.Existing = matches[0].Grade;
        }
    }

    private static void MarkDuplicateRows(CsvSchema schema, List<CsvRow> rows)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var key = GetKey(schema, row.Data);
            if (string.IsNullOrEmpty(key))
                continue;
            if (!seen.Add(key))
                AddError(row, schema.KeyColumn, "bị trùng trong tệp CSV.");
        }
    }

    private async Task ApplyAsync(CsvSchema schema, CsvRow row, CancellationToken cancellationToken)
    {
        switch (schema.Slug)
        {
            case "students":
                await ApplyStudentAsync(row, cancellationToken);
                break;
            case "courses":
                await ApplyCourseAsync(row, cancellationToken);
                break;
            case "class-sections":
                await ApplyClassSectionAsync(row, cancellationToken);
                break;
            case "grades":
                ApplyGrade(row);
                break;
        }
    }

    private async Task ApplyStudentAsync(CsvRow row, CancellationToken cancellationToken)
    {
        var data = (StudentData)row.Data!;
        Student student;
        if (row.Exists)
        {
            student = await _db.Students.SingleAsync(
                item => item.StudentCode == data.StudentCode,
                cancellationToken);
        }
        else
        {
            var identity = await _identityService.CreateUserAsync(data.Email, data.Password, "Student");
            if (!identity.Succeeded || identity.Data is null)
            {
                _logger.LogWarning(
                    "CSV student account creation failed for {Email}: {IdentityError}.",
                    data.Email,
                    identity.Error);
                AddError(row, PasswordHeader, "không thể tạo tài khoản; hãy kiểm tra email và chính sách mật khẩu.");
                return;
            }

            student = new Student
            {
                StudentCode = data.StudentCode,
                UserId = identity.Data
            };
            await _db.Students.AddAsync(student, cancellationToken);
        }

        student.FullName = data.FullName;
        student.DateOfBirth = data.DateOfBirth!.Value;
        student.Gender = data.Gender;
        student.PhoneNumber = data.PhoneNumber;
        student.Address = data.Address;
        student.Email = data.Email;
        student.Major = data.Major;
        student.EnrollmentYear = data.EnrollmentYear!.Value;
    }

    private async Task ApplyCourseAsync(CsvRow row, CancellationToken cancellationToken)
    {
        var data = (CourseData)row.Data!;
        var course = row.Exists
            ? await _db.Courses.SingleAsync(item => item.CourseCode == data.CourseCode, cancellationToken)
            : new Course { CourseCode = data.CourseCode };
        course.Name = data.Name;
        course.Credits = data.Credits!.Value;
        course.Description = data.Description;
        if (!row.Exists)
            _db.Courses.Add(course);
    }

    private async Task ApplyClassSectionAsync(CsvRow row, CancellationToken cancellationToken)
    {
        var data = (ClassSectionData)row.Data!;
        var course = await _db.Courses.SingleAsync(
            item => item.CourseCode == data.CourseCode,
            cancellationToken);
        var faculty = await _db.Faculties.SingleAsync(
            item => item.FacultyCode == data.FacultyCode,
            cancellationToken);
        var section = row.Exists
            ? await _db.ClassSections.SingleAsync(
                item => item.Id == ((ClassSection)row.Existing!).Id,
                cancellationToken)
            : new ClassSection
            {
                CourseId = course.Id,
                FacultyId = faculty.Id,
                Semester = data.Semester,
                Schedule = data.Schedule
            };
        section.MaxStudents = data.MaxStudents!.Value;
        section.Schedule = data.Schedule;
        if (!row.Exists)
            _db.ClassSections.Add(section);
    }

    private void ApplyGrade(CsvRow row)
    {
        var data = (GradeData)row.Data!;
        var enrollment = row.ExistingEnrollment!;
        var grade = enrollment.Grade;
        if (grade is null)
        {
            grade = new Grade { EnrollmentId = enrollment.Id };
            enrollment.Grade = grade;
            _db.Grades.Add(grade);
        }

        grade.ProcessScore = data.ProcessScore;
        grade.MidtermScore = data.MidtermScore;
        grade.FinalScore = data.FinalScore;
        grade.TotalScore10 = GradeCalculator.CalculateTotal(data.ProcessScore, data.MidtermScore, data.FinalScore);
        grade.Score4 = grade.TotalScore10.HasValue
            ? GradeCalculator.ToScale4(grade.TotalScore10.Value)
            : null;
    }

    private async Task WriteStudentsAsync(CsvWriter csv, CsvExportOptions options, CancellationToken cancellationToken)
    {
        var query = _db.Students.AsNoTracking().AsQueryable();
        if (!options.All)
        {
            if (!string.IsNullOrWhiteSpace(options.Search))
            {
                var search = options.Search.Trim();
                query = query.Where(student => student.StudentCode.Contains(search) || student.FullName.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(options.Major))
            {
                var major = options.Major.Trim();
                query = query.Where(student => student.Major == major);
            }
        }

        for (var offset = 0; ; offset += BatchSize)
        {
            var batch = await query.OrderBy(student => student.StudentCode)
                .Skip(offset).Take(BatchSize).ToListAsync(cancellationToken);
            foreach (var student in batch)
            {
                WriteRecord(csv,
                [
                    student.StudentCode,
                    student.FullName,
                    student.DateOfBirth.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    student.Gender,
                    student.PhoneNumber ?? string.Empty,
                    student.Address ?? string.Empty,
                    student.Email,
                    student.Major,
                    student.EnrollmentYear.ToString(CultureInfo.InvariantCulture),
                    string.Empty
                ]);
            }

            if (batch.Count < BatchSize) break;
            await csv.FlushAsync();
        }
    }

    private async Task WriteCoursesAsync(CsvWriter csv, CancellationToken cancellationToken)
    {
        for (var offset = 0; ; offset += BatchSize)
        {
            var batch = await _db.Courses.AsNoTracking().OrderBy(course => course.CourseCode)
                .Skip(offset).Take(BatchSize).ToListAsync(cancellationToken);
            foreach (var course in batch)
                WriteRecord(csv,
                [
                    course.CourseCode,
                    course.Name,
                    course.Credits.ToString(CultureInfo.InvariantCulture),
                    course.Description ?? string.Empty
                ]);

            if (batch.Count < BatchSize) break;
            await csv.FlushAsync();
        }
    }

    private async Task WriteClassSectionsAsync(
        CsvWriter csv,
        CsvExportOptions options,
        CancellationToken cancellationToken)
    {
        var query = _db.ClassSections.AsNoTracking()
            .Include(section => section.Course)
            .Include(section => section.Faculty)
            .AsQueryable();
        if (options.FacultyId.HasValue)
            query = query.Where(section => section.FacultyId == options.FacultyId.Value);
        if (!options.All && !string.IsNullOrWhiteSpace(options.Semester))
        {
            var semester = options.Semester.Trim();
            query = query.Where(section => section.Semester == semester);
        }

        for (var offset = 0; ; offset += BatchSize)
        {
            var orderedQuery = options.FacultyId.HasValue
                ? query.OrderBy(section => section.Id)
                : query.OrderBy(section => section.Semester).ThenBy(section => section.Course.CourseCode);
            var batch = await orderedQuery
                .Skip(offset).Take(BatchSize).ToListAsync(cancellationToken);
            foreach (var section in batch)
                WriteRecord(csv,
                [
                    section.Course.CourseCode,
                    section.Faculty.FacultyCode,
                    section.Semester,
                    section.MaxStudents.ToString(CultureInfo.InvariantCulture),
                    section.Schedule ?? string.Empty
                ]);

            if (batch.Count < BatchSize) break;
            await csv.FlushAsync();
        }
    }

    private async Task WriteGradesAsync(
        CsvWriter csv,
        CsvExportOptions options,
        CancellationToken cancellationToken)
    {
        if (!options.ClassSectionId.HasValue)
            throw new InvalidDataException("Cần chọn lớp để xuất bảng điểm.");

        var query = _db.Enrollments.AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Grade)
            .Include(enrollment => enrollment.ClassSection).ThenInclude(section => section.Course)
            .Include(enrollment => enrollment.ClassSection).ThenInclude(section => section.Faculty)
            .Where(enrollment =>
                enrollment.ClassSectionId == options.ClassSectionId.Value &&
                enrollment.Status == EnrollmentStatus.Registered);
        if (options.FacultyId.HasValue)
            query = query.Where(enrollment => enrollment.ClassSection.FacultyId == options.FacultyId.Value);

        for (var offset = 0; ; offset += BatchSize)
        {
            var batch = await query.OrderBy(enrollment => enrollment.Student.StudentCode)
                .Skip(offset).Take(BatchSize).ToListAsync(cancellationToken);
            foreach (var enrollment in batch)
            {
                var grade = enrollment.Grade;
                WriteRecord(csv,
                [
                    enrollment.Student.StudentCode,
                    enrollment.ClassSection.Course.CourseCode,
                    enrollment.ClassSection.Faculty.FacultyCode,
                    enrollment.ClassSection.Semester,
                    enrollment.ClassSection.Schedule ?? string.Empty,
                    FormatScore(grade?.ProcessScore),
                    FormatScore(grade?.MidtermScore),
                    FormatScore(grade?.FinalScore),
                    FormatScore(grade?.TotalScore10),
                    FormatScore(grade?.Score4)
                ]);
            }

            if (batch.Count < BatchSize) break;
            await csv.FlushAsync();
        }
    }

    private static CsvPreviewResultDto BuildPreview(CsvSchema schema, IReadOnlyList<CsvRow> rows)
    {
        var previewRows = rows.Take(PreviewRows).Select(row =>
        {
            var values = new Dictionary<string, string>(row.Values, StringComparer.OrdinalIgnoreCase);
            if (values.ContainsKey(PasswordHeader))
                values[PasswordHeader] = string.IsNullOrWhiteSpace(values[PasswordHeader]) ? string.Empty : "••••••";
            return new CsvPreviewRowDto(
                row.LineNumber,
                values,
                row.Errors.Count == 0,
                row.Exists,
                row.Errors.ToArray());
        }).ToArray();

        return new CsvPreviewResultDto(
            schema.Slug,
            schema.Headers,
            rows.Count,
            rows.Count(row => row.Errors.Count == 0),
            rows.Count(row => row.Errors.Count > 0),
            rows.Count(row => row.Exists),
            previewRows);
    }

    private static async Task<string> BuildErrorCsvAsync(
        CsvSchema schema,
        IReadOnlyList<CsvRow> rows,
        CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        await using (var writer = CreateWriter(stream))
        using (var csv = new CsvWriter(writer, CreateCsvConfiguration()))
        {
            var headers = rows.First().OriginalHeaders.Concat(["Lỗi"]).ToArray();
            WriteHeader(csv, headers);
            foreach (var row in rows.Where(row => row.Errors.Count > 0))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var values = row.RawValues.ToArray();
                for (var index = 0; index < row.OriginalHeaders.Length; index++)
                {
                    if (string.Equals(NormalizeHeader(row.OriginalHeaders[index]), NormalizeHeader(PasswordHeader), StringComparison.OrdinalIgnoreCase))
                        values[index] = string.Empty;
                }
                WriteRecord(csv, values.Concat([string.Join("; ", row.Errors)]).ToArray());
            }

            await csv.FlushAsync();
            await writer.FlushAsync(cancellationToken);
        }

        return Convert.ToBase64String(stream.ToArray());
    }

    private static StreamWriter CreateWriter(Stream stream) =>
        new(stream, new UTF8Encoding(true), 4096, leaveOpen: true);

    private static CsvConfiguration CreateCsvConfiguration() => new(CultureInfo.InvariantCulture)
    {
        Mode = CsvMode.RFC4180,
        NewLine = "\r\n",
        IgnoreBlankLines = true,
        TrimOptions = TrimOptions.None,
        MissingFieldFound = null
    };

    private static void WriteHeader(CsvWriter csv, IEnumerable<string> headers) =>
        WriteRecord(csv, headers);

    private static void WriteRecord(CsvWriter csv, IEnumerable<string?> values)
    {
        foreach (var value in values)
            csv.WriteField(Sanitize(value ?? string.Empty));
        csv.NextRecord();
    }

    private static string Sanitize(string value) =>
        value.Length > 0 && value[0] is '=' or '+' or '-' or '@'
            ? $"'{value}"
            : value;

    private static CsvSchema GetSchema(string entity)
    {
        if (Schemas.TryGetValue(entity.Trim(), out var schema))
            return schema;
        throw new InvalidDataException("Loại dữ liệu CSV không hợp lệ.");
    }

    private static ConflictResolution ParseConflictResolution(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "skip" => ConflictResolution.Skip,
            "update" => ConflictResolution.Update,
            "error" => ConflictResolution.Error,
            _ => throw new InvalidDataException("Cách xử lý dữ liệu đã tồn tại không hợp lệ.")
        };

    private static string NormalizeHeader(string value) => value.Trim().ToUpperInvariant();

    private static string Required(CsvRow row, string header)
    {
        var value = Optional(row, header);
        if (value is null)
        {
            AddError(row, header, "bắt buộc.");
            return string.Empty;
        }

        return value;
    }

    private static string? Optional(CsvRow row, string header) =>
        row.Values.TryGetValue(header, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

    private static int? ParseInteger(CsvRow row, string header, bool required)
    {
        var value = Optional(row, header);
        if (value is null)
        {
            if (required) AddError(row, header, "bắt buộc.");
            return null;
        }

        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            AddError(row, header, "phải là số nguyên.");
            return null;
        }

        return parsed;
    }

    private static double? ParseScore(CsvRow row, string header)
    {
        var value = Optional(row, header);
        if (value is null)
            return null;
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            AddError(row, header, "phải là số hợp lệ.");
            return null;
        }

        var maximum = header == "Score4" ? 4 : 10;
        if (parsed < 0 || parsed > maximum)
            AddError(row, header, $"phải nằm trong khoảng 0–{maximum}.");
        return parsed;
    }

    private static void AddError(CsvRow row, string column, string reason) =>
        row.Errors.Add($"Cột {column}: {reason}");

    private static string? GetKey(CsvSchema schema, object? data) =>
        (schema.Slug, data) switch
        {
            ("students", StudentData value) => value.StudentCode,
            ("courses", CourseData value) => value.CourseCode,
            ("class-sections", ClassSectionData value) =>
                MakeClassKey(value.CourseCode, value.FacultyCode, value.Semester, value.Schedule),
            ("grades", GradeData value) =>
                MakeGradeKey(value.StudentCode, value.CourseCode, value.FacultyCode, value.Semester, value.Schedule),
            _ => null
        };

    private static string MakeClassKey(string courseCode, string facultyCode, string semester, string? schedule) =>
        string.Join("|", courseCode.Trim(), facultyCode.Trim(), semester.Trim(), (schedule ?? string.Empty).Trim())
            .ToUpperInvariant();

    private static string MakeGradeKey(
        string studentCode,
        string courseCode,
        string facultyCode,
        string semester,
        string? schedule) =>
        string.Join("|", studentCode.Trim(), courseCode.Trim(), facultyCode.Trim(), semester.Trim(), (schedule ?? string.Empty).Trim())
            .ToUpperInvariant();

    private static string? FormatScore(double? value) =>
        value?.ToString("0.##", CultureInfo.InvariantCulture);

    private sealed record CsvSchema(
        string Slug,
        string FileName,
        string[] Headers,
        string[] RequiredHeaders,
        string[][] Examples)
    {
        public string KeyColumn => Slug switch
        {
            "students" => "StudentCode",
            "courses" => "CourseCode",
            "class-sections" => "CourseCode",
            _ => "StudentCode"
        };
    }

    private sealed record ParsedCsv(string[] Headers, List<CsvRow> Rows);

    private sealed class CsvRow(
        int lineNumber,
        string[] originalHeaders,
        string[] rawValues,
        Dictionary<string, string> values)
    {
        public int LineNumber { get; } = lineNumber;
        public string[] OriginalHeaders { get; } = originalHeaders;
        public string[] RawValues { get; } = rawValues;
        public Dictionary<string, string> Values { get; } = values;
        public List<string> Errors { get; } = new();
        public object? Data { get; set; }
        public object? Existing { get; set; }
        public Enrollment? ExistingEnrollment { get; set; }
        public bool Exists { get; set; }
    }

    private sealed record StudentData(
        string StudentCode,
        string FullName,
        DateTime? DateOfBirth,
        string Gender,
        string? PhoneNumber,
        string? Address,
        string Email,
        string Major,
        int? EnrollmentYear,
        string Password);

    private sealed record CourseData(string CourseCode, string Name, int? Credits, string? Description);

    private sealed record ClassSectionData(
        string CourseCode,
        string FacultyCode,
        string Semester,
        int? MaxStudents,
        string? Schedule);

    private sealed record GradeData(
        string StudentCode,
        string CourseCode,
        string FacultyCode,
        string Semester,
        string? Schedule,
        double? ProcessScore,
        double? MidtermScore,
        double? FinalScore);

    private enum ConflictResolution
    {
        Skip,
        Update,
        Error
    }
}
