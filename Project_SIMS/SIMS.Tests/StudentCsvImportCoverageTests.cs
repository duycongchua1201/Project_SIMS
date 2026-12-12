using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using SIMS.Application.Common;
using SIMS.Application.Interfaces;
using SIMS.Domain.Interfaces;
using SIMS.Infrastructure;
using System.Text;

namespace SIMS.Tests;

public class StudentCsvImportCoverageTests
{
    private const string Header = "StudentCode,FullName,DateOfBirth,Gender,PhoneNumber,Address,Email,Major,EnrollmentYear,Password";

    [Fact]
    [Trait("TestCase", "TC11")]
    public async Task ImportAsync_ValidFile_ImportsRows()
    {
        var fixture = Fixture();
        var result = await Import(fixture.Service, Csv(Row("ST-001", "student1@example.com")));

        result.TotalRows.Should().Be(1);
        result.Imported.Should().Be(1);
        result.Skipped.Should().Be(0);
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC11")]
    public async Task ImportAsync_InvalidRows_SkipsRowsWithLineNumbers()
    {
        var fixture = Fixture();
        var csv = string.Join('\n', Header, Row("ST-001", "valid@example.com"),
            "ST-002,Bad Date,not-a-date,Male,,Address,bad@example.com,Software,2024,Student@123");

        var result = await Import(fixture.Service, csv);

        result.TotalRows.Should().Be(2);
        result.Imported.Should().Be(1);
        result.Skipped.Should().Be(1);
        result.Errors.Should().ContainSingle(error => error.LineNumber == 3);
    }

    [Fact]
    [Trait("TestCase", "TC11")]
    public async Task ImportAsync_DuplicateIds_SkipsDuplicateRow()
    {
        var fixture = Fixture();
        var result = await Import(fixture.Service, Csv(Row("ST-001", "one@example.com"), Row("ST-001", "two@example.com")));

        result.Imported.Should().Be(1);
        result.Skipped.Should().Be(1);
        result.Errors.Should().ContainSingle(error => error.LineNumber == 3);
    }

    [Fact]
    [Trait("TestCase", "TC11")]
    public async Task ImportAsync_EmptyFile_ReturnsLineOneError()
    {
        var fixture = Fixture();
        var result = await Import(fixture.Service, string.Empty);

        result.TotalRows.Should().Be(0);
        result.Imported.Should().Be(0);
        result.Errors.Should().ContainSingle(error => error.LineNumber == 1);
    }

    [Fact]
    [Trait("TestCase", "TC11")]
    public async Task ImportAsync_GeneratedTenThousandRows_ImportsAllRows()
    {
        var fixture = Fixture();
        var builder = new StringBuilder(Header);
        for (var index = 1; index <= 10_000; index++)
            builder.Append('\n').Append(Row($"ST-{index:00000}", $"student{index}@example.com"));

        var result = await Import(fixture.Service, builder.ToString());

        result.TotalRows.Should().Be(10_000);
        result.Imported.Should().Be(10_000);
        result.Skipped.Should().Be(0);
        fixture.StudentService.Verify(service => service.CreateBatchAsync(It.IsAny<IEnumerable<(SIMS.Application.DTOs.CreateStudentDto Dto, string UserId)>>()), Times.Exactly(10));
    }

    private static string Csv(params string[] rows) => string.Join('\n', new[] { Header }.Concat(rows));

    private static string Row(string code, string email) =>
        $"{code},Student {code},01/02/2000,Male,,Address,{email},Software Engineering,2024,Student@123";

    private static async Task<SIMS.Application.DTOs.ImportResult> Import(StudentCsvImportService service, string csv)
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        return await service.ImportAsync(stream);
    }

    private static FixtureData Fixture()
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        var students = new Mock<IStudentRepository>();
        students.Setup(repository => repository.GetExistingStudentCodesAsync(
                It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(Array.Empty<string>());
        unitOfWork.SetupGet(work => work.Students).Returns(students.Object);

        var identity = new Mock<IIdentityService>();
        identity.Setup(service => service.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), "Student"))
            .ReturnsAsync((string email, string _, string _) => Result<string>.Success($"user-{email}"));
        identity.Setup(service => service.DeleteUserAsync(It.IsAny<string>())).ReturnsAsync(Result.Success());

        var studentService = new Mock<IStudentService>();
        studentService.Setup(service => service.CreateBatchAsync(It.IsAny<IEnumerable<(SIMS.Application.DTOs.CreateStudentDto Dto, string UserId)>>()))
            .ReturnsAsync(Result.Success());

        return new FixtureData(
            new StudentCsvImportService(studentService.Object, identity.Object, unitOfWork.Object,
                Mock.Of<ILogger<StudentCsvImportService>>()), studentService);
    }

    private sealed record FixtureData(StudentCsvImportService Service, Mock<IStudentService> StudentService);
}

