using System.Text;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Infrastructure;
using SIMS.Persistence.Data;

namespace SIMS.Tests;

public sealed class CsvDataServiceTests
{
    [Fact]
    public async Task PreviewAsync_ParsesUtf8VietnameseAndQuotedFields()
    {
        await using var db = CreateContext();
        var service = CreateService(db);
        const string csv = " coursecode , NAME , credits , description \r\n" +
                           "CS101,\"Toán, \"\"Nâng cao\"\"\",3,\"Mô tả tiếng Việt, có dấu phẩy\r\nvà dòng mới\"";
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        var result = await service.PreviewAsync("courses", input, CancellationToken.None);

        result.TotalRows.Should().Be(1);
        result.ErrorRows.Should().Be(0);
        result.Rows[0].Values["Name"].Should().Be("Toán, \"Nâng cao\"");
        result.Rows[0].Values["Description"].Should().Be("Mô tả tiếng Việt, có dấu phẩy\r\nvà dòng mới");
    }

    [Fact]
    public async Task PreviewAsync_RejectsEmptyFileAndMissingHeaders()
    {
        await using var db = CreateContext();
        var service = CreateService(db);
        await using var empty = new MemoryStream();
        await using var wrongHeader = new MemoryStream(Encoding.UTF8.GetBytes("Wrong,Headers\r\nvalue,value"));

        var emptyError = await Assert.ThrowsAsync<InvalidDataException>(
            () => service.PreviewAsync("courses", empty, CancellationToken.None));
        var headerError = await Assert.ThrowsAsync<InvalidDataException>(
            () => service.PreviewAsync("courses", wrongHeader, CancellationToken.None));

        emptyError.Message.Should().Contain("rỗng");
        headerError.Message.Should().Contain("Thiếu cột");
    }

    [Fact]
    public async Task PreviewAsync_ReportsInvalidTypedValueByColumn()
    {
        await using var db = CreateContext();
        var service = CreateService(db);
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(
            "CourseCode,Name,Credits,Description\r\nCS101,Toán,abc,Mô tả"));

        var result = await service.PreviewAsync("courses", input, CancellationToken.None);

        result.ErrorRows.Should().Be(1);
        result.Rows[0].Errors.Should().Contain(error => error.Contains("Cột Credits"));
    }

    [Fact]
    public async Task PreviewAsync_ReportsMissingEnrollmentAndOutOfRangeGrade()
    {
        await using var db = CreateContext();
        var service = CreateService(db);
        const string csv = "StudentCode,CourseCode,FacultyCode,Semester,Schedule,ProcessScore,MidtermScore,FinalScore,TotalScore10,Score4\r\n" +
                           "ST-001,CS101,FAC01,2026-1,,8,8,11,,";
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        var result = await service.PreviewAsync("grades", input, CancellationToken.None);

        result.ErrorRows.Should().Be(1);
        result.Rows[0].Errors.Should().Contain(error => error.Contains("Cột FinalScore"));
        result.Rows[0].Errors.Should().Contain(error => error.Contains("Cột StudentCode"));
    }

    [Fact]
    public async Task ImportAsync_ClassSectionResolvesCourseAndFacultyCodes()
    {
        await using var db = CreateContext();
        db.Courses.Add(new Course { CourseCode = "CS101", Name = "Toán", Credits = 3 });
        db.Faculties.Add(new Faculty
        {
            FacultyCode = "FAC01",
            FullName = "Giảng viên mẫu",
            Department = "Khoa học",
            Email = "faculty@example.com",
            UserId = "faculty-user"
        });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(
            "CourseCode,FacultyCode,Semester,MaxStudents,Schedule\r\nCS101,FAC01,2026-1,40,\"Thứ 2, 07:30\""));

        var result = await service.ImportAsync(
            "class-sections",
            input,
            "update",
            "test-user",
            "classes.csv",
            CancellationToken.None);

        result.Added.Should().Be(1);
        result.ErrorCount.Should().Be(0);
        var section = await db.ClassSections.Include(item => item.Course).Include(item => item.Faculty).SingleAsync();
        section.Course.CourseCode.Should().Be("CS101");
        section.Faculty.FacultyCode.Should().Be("FAC01");
        section.Schedule.Should().Be("Thứ 2, 07:30");
    }

    [Fact]
    public async Task ExportThenImport_CourseDataRoundTrips()
    {
        await using var db = CreateContext();
        const string originalName = "Môn học, \"Cơ sở dữ liệu\"";
        const string originalDescription = "Nội dung tiếng Việt\r\nDòng thứ hai";
        db.Courses.Add(new Course
        {
            CourseCode = "CS101",
            Name = originalName,
            Credits = 3,
            Description = originalDescription
        });
        await db.SaveChangesAsync();
        var service = CreateService(db);
        await using var output = new MemoryStream();

        await service.WriteExportAsync("courses", new(), output, CancellationToken.None);
        output.ToArray().Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        output.Position = 0;
        var preview = await service.PreviewAsync("courses", output, CancellationToken.None);
        preview.Rows[0].Values["Name"].Should().Be(originalName);
        preview.Rows[0].Values["Description"].Should().Be(originalDescription);

        output.Position = 0;
        var result = await service.ImportAsync(
            "courses",
            output,
            "update",
            "test-user",
            "courses.csv",
            CancellationToken.None);

        result.Added.Should().Be(0);
        result.Updated.Should().Be(1);
        result.ErrorCount.Should().Be(0);
        var imported = await db.Courses.AsNoTracking().SingleAsync(course => course.CourseCode == "CS101");
        imported.Name.Should().Be(originalName);
        imported.Description.Should().Be(originalDescription);
        imported.Credits.Should().Be(3);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static CsvDataService CreateService(ApplicationDbContext db) =>
        new(db, Mock.Of<IIdentityService>(), NullLogger<CsvDataService>.Instance);
}
