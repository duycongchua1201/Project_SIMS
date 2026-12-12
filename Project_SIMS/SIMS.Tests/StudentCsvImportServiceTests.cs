using Microsoft.Extensions.Logging;
using Moq;
using SIMS.Application.Common;
using SIMS.Application.Interfaces;
using SIMS.Domain.Interfaces;
using SIMS.Infrastructure;

namespace SIMS.Tests;

public class StudentCsvImportServiceTests
{
    [Fact]
    public async Task ImportAsync_StreamsRowsAndReportsDuplicateStudentCodes()
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        var students = new Mock<IStudentRepository>();
        students.Setup(repository => repository.GetExistingStudentCodesAsync(
                It.Is<IReadOnlyCollection<string>>(codes => codes.Contains("DB-001"))))
            .ReturnsAsync(new[] { "DB-001" });
        unitOfWork.SetupGet(work => work.Students).Returns(students.Object);

        var identity = new Mock<IIdentityService>();
        identity.Setup(service => service.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), "Student"))
            .ReturnsAsync((string email, string _, string _) => Result<string>.Success($"user-{email}"));

        var studentService = new Mock<IStudentService>();
        studentService.Setup(service => service.CreateBatchAsync(It.IsAny<IEnumerable<(SIMS.Application.DTOs.CreateStudentDto Dto, string UserId)>>()))
            .ReturnsAsync(Result.Success());

        var service = new StudentCsvImportService(
            studentService.Object,
            identity.Object,
            unitOfWork.Object,
            Mock.Of<ILogger<StudentCsvImportService>>());
        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            "StudentCode,FullName,DateOfBirth,Gender,PhoneNumber,Address,Email,Major,EnrollmentYear,Password\n" +
            "NEW-001,Valid Student,2000-01-01,Male,,Address,new@example.com,Software Engineering,2024,Student@123\n" +
            "NEW-001,Duplicate Student,2000-01-01,Male,,Address,duplicate@example.com,Software Engineering,2024,Student@123\n" +
            "DB-001,Existing Student,2000-01-01,Male,,Address,existing@example.com,Software Engineering,2024,Student@123\n"));

        var result = await service.ImportAsync(stream);

        Assert.Equal(3, result.TotalRows);
        Assert.Equal(1, result.Imported);
        Assert.Equal(2, result.Skipped);
        Assert.Equal(2, result.Errors.Count);
        studentService.Verify(service => service.CreateBatchAsync(It.IsAny<IEnumerable<(SIMS.Application.DTOs.CreateStudentDto Dto, string UserId)>>()), Times.Once);
    }
}
