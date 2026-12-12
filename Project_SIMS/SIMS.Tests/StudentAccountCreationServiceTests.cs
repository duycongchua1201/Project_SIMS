using Moq;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Services;
using SIMS.Domain.Interfaces;
using SIMS.Persistence.Identity;

namespace SIMS.Tests;

public sealed class StudentAccountCreationServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesStudentRoleAccountAndLinksStudent()
    {
        var fixture = new Fixture();
        fixture.Identity.Setup(identity => identity.CreateUserAsync(
                "student@example.com", It.IsAny<string>(), "Student", true))
            .ReturnsAsync(Result<string>.Success("user-1"));
        fixture.Students.Setup(service => service.CreateAsync(fixture.Student, "user-1"))
            .ReturnsAsync(Result<SIMS.Application.DTOs.StudentDto>.Success(new()));

        var result = await fixture.Service.CreateAsync(fixture.Student);

        Assert.True(result.Succeeded);
        Assert.Equal("student@example.com", result.Data!.Email);
        Assert.False(string.IsNullOrWhiteSpace(result.Data.TemporaryPassword));
        fixture.Identity.Verify(identity => identity.CreateUserAsync(
            "student@example.com", It.IsAny<string>(), "Student", true), Times.Once);
        fixture.Students.Verify(service => service.CreateAsync(fixture.Student, "user-1"), Times.Once);
        fixture.Transaction.Verify(transaction => transaction.CommitAsync(default), Times.Once);
        fixture.Transaction.Verify(transaction => transaction.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmailRollsBackAndDoesNotCreateStudent()
    {
        var fixture = new Fixture();
        fixture.Identity.Setup(identity => identity.CreateUserAsync(
                "student@example.com", It.IsAny<string>(), "Student", true))
            .ReturnsAsync(Result<string>.Fail("An account with this email already exists."));

        var result = await fixture.Service.CreateAsync(fixture.Student);

        Assert.False(result.Succeeded);
        fixture.Students.Verify(service => service.CreateAsync(
            It.IsAny<CreateStudentDto>(), It.IsAny<string>()), Times.Never);
        fixture.Transaction.Verify(transaction => transaction.RollbackAsync(default), Times.Once);
        fixture.Transaction.Verify(transaction => transaction.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task IdentityService_CreateUserAsync_RejectsAnExistingEmail()
    {
        var existingUser = new ApplicationUser { Id = "existing-user", Email = "student@example.com" };
        var userStore = new Mock<IUserStore<ApplicationUser>>();
        var userManager = new Mock<UserManager<ApplicationUser>>(
            userStore.Object,
            Options.Create(new IdentityOptions()),
            Mock.Of<IPasswordHasher<ApplicationUser>>(),
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            Mock.Of<ILookupNormalizer>(),
            new IdentityErrorDescriber(),
            Mock.Of<IServiceProvider>(),
            Mock.Of<ILogger<UserManager<ApplicationUser>>>());
        userManager.Setup(manager => manager.FindByEmailAsync("student@example.com"))
            .ReturnsAsync(existingUser);

        var result = await new IdentityService(userManager.Object)
            .CreateUserAsync("student@example.com", "temporary", "Student", mustChangePassword: true);

        Assert.False(result.Succeeded);
        Assert.Contains("already exists", result.Error);
        userManager.Verify(manager => manager.CreateAsync(
            It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
        userManager.Verify(manager => manager.AddToRoleAsync(
            It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_StudentRecordFailureRollsBackIdentityAccount()
    {
        var fixture = new Fixture();
        fixture.Identity.Setup(identity => identity.CreateUserAsync(
                "student@example.com", It.IsAny<string>(), "Student", true))
            .ReturnsAsync(Result<string>.Success("user-1"));
        fixture.Students.Setup(service => service.CreateAsync(fixture.Student, "user-1"))
            .ReturnsAsync(Result<SIMS.Application.DTOs.StudentDto>.Fail("Student code already exists."));

        var result = await fixture.Service.CreateAsync(fixture.Student);

        Assert.False(result.Succeeded);
        fixture.Transaction.Verify(transaction => transaction.RollbackAsync(default), Times.Once);
        fixture.Transaction.Verify(transaction => transaction.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class Fixture
    {
        public CreateStudentDto Student { get; } = new()
        {
            StudentCode = "ST-001",
            FullName = "Test Student",
            DateOfBirth = new DateTime(2000, 1, 1),
            Gender = "Other",
            Email = "student@example.com",
            Major = "Software Engineering",
            EnrollmentYear = 2024
        };

        public Mock<IIdentityService> Identity { get; } = new();
        public Mock<IStudentService> Students { get; } = new();
        public Mock<IUnitOfWorkTransaction> Transaction { get; } = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        public IStudentAccountCreationService Service { get; }

        public Fixture()
        {
            Transaction.Setup(transaction => transaction.CommitAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            Transaction.Setup(transaction => transaction.RollbackAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            Transaction.Setup(transaction => transaction.DisposeAsync())
                .Returns(ValueTask.CompletedTask);
            _unitOfWork.Setup(work => work.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(Transaction.Object);

            Service = new StudentAccountCreationService(
                _unitOfWork.Object, Identity.Object, Students.Object);
        }
    }
}
