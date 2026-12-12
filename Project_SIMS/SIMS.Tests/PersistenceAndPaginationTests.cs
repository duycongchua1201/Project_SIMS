using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;
using SIMS.Persistence.Repositories;

namespace SIMS.Tests;

public class PersistenceAndPaginationTests
{
    [Fact]
    [Trait("TestCase", "TC05")]
    public async Task StudentRepository_GetExistingStudentCodesAsync_ReturnsMatchingPersistedCodes()
    {
        await using var context = CreateContext();
        context.Students.AddRange(
            new Student { Id = 1, StudentCode = "ST-002", FullName = "Two" },
            new Student { Id = 2, StudentCode = "ST-001", FullName = "One" });
        await context.SaveChangesAsync();

        var codes = await new StudentRepository(context)
            .GetExistingStudentCodesAsync(new[] { "ST-001", "ST-002", "ST-999" });

        codes.Should().BeEquivalentTo(new[] { "ST-001", "ST-002" });
    }

    [Fact]
    [Trait("TestCase", "TC03")]
    public async Task   GetPagedAsync_UsesOrderingFilteringAndPageMetadata()
    {
        await using var context = CreateContext();
        context.Students.AddRange(Enumerable.Range(1, 25).Select(index => new Student
        {
            Id = index,
            StudentCode = $"ST-{index:000}",
            FullName = index == 12 ? "Alice Example" : $"Student {index}",
            Major = index % 2 == 0 ? "Software" : "Business",
            Email = $"student{index}@example.com"
        }));
        await context.SaveChangesAsync();

        var service = new StudentService(new UnitOfWork(context));
        var page = await service.GetPagedAsync(null, "Software", 2, 5);

        page.TotalCount.Should().Be(12);
        page.Page.Should().Be(2);
        page.PageSize.Should().Be(5);
        page.Items.Should().HaveCount(5);
        page.Items.Select(student => student.StudentCode).Should().BeInAscendingOrder();
        page.Items.Should().NotContain(student => student.Major != "Software");
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}
