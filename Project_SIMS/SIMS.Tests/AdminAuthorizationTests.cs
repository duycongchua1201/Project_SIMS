using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Student_Information_Management_System.Controllers;

namespace SIMS.Tests;

public class AdminAuthorizationTests
{
    [Fact]
    [Trait("TestCase", "TC10")]
    public void AdminActions_RequireAdministratorRole()
    {
        var studentAdminActions = new[] { "Index", "Create", "CreatedAccount", "Edit", "Delete", "Details" };
        foreach (var actionName in studentAdminActions)
        {
            var actions = typeof(StudentController).GetMethods()
                .Where(method => method.Name == actionName);
            actions.Should().NotBeEmpty($"{actionName} should be an action");
            foreach (var action in actions)
            {
                var authorization = action.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                    .Cast<AuthorizeAttribute>()
                    .SingleOrDefault();
                authorization.Should().NotBeNull($"{actionName} must require authorization");
                authorization!.Roles.Should().Be("Administrator");
            }
        }

        var transcriptAuthorization = typeof(StudentController).GetMethod(nameof(StudentController.MyTranscript))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();
        transcriptAuthorization.Roles.Should().Be("Student");
    }

    [Fact]
    [Trait("TestCase", "TC10")]
    public void OtherAdminControllers_HaveRolesAuthorizationAttribute()
    {
        var adminControllers = new[]
        {
            typeof(CourseController),
            typeof(FacultyController),
            typeof(StudentImportController)
        };

        foreach (var controller in adminControllers)
        {
            var authorization = controller.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .SingleOrDefault();

            authorization.Should().NotBeNull($"{controller.Name} must require authorization");
            authorization!.Roles.Should().NotBeNullOrWhiteSpace($"{controller.Name} must specify authorized roles");
        }
    }

    [Fact]
    public void CsvImportActions_RequireAdministratorRole()
    {
        foreach (var actionName in new[] { "Index", "Template", "Preview", "Import" })
        {
            var action = typeof(CsvDataController).GetMethods()
                .Single(method => method.Name == actionName);
            var authorization = action.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .SingleOrDefault();

            authorization.Should().NotBeNull($"{actionName} must be administrator-only");
            authorization!.Roles.Should().Be("Administrator");
        }
    }
}
