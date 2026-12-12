using FluentAssertions;
using OpenQA.Selenium.Support.UI;
using SIMS.UiTests.Pages;

namespace SIMS.UiTests;

[Collection("UI")]
public sealed class StudentManagementUiTests
{
    private readonly UiTestFixture _fixture;

    public StudentManagementUiTests(UiTestFixture fixture) => _fixture = fixture;

    [Fact]
    [Trait("TestCase", "TC01")]
    public void Login_AdminCredentials_RedirectsToHome()
    {
        var login = new LoginPage(_fixture.Driver).Open(_fixture.Configuration.BaseUrl);
        login.Login(_fixture.Configuration.Admin.Email, _fixture.Configuration.Admin.Password);

        new WebDriverWait(_fixture.Driver, TimeSpan.FromSeconds(10))
            .Until(driver => driver.Url.Contains("/Home", StringComparison.OrdinalIgnoreCase));
        _fixture.Driver.Title.Should().Contain("SIMS");
    }

    [Fact]
    [Trait("TestCase", "TC02")]
    public void Login_WrongPassword_ShowsValidationError()
    {
        var login = new LoginPage(_fixture.Driver).Open(_fixture.Configuration.BaseUrl);
        login.Login(_fixture.Configuration.Admin.Email, "WrongPassword@123");

        login.HasLoginError().Should().BeTrue();
        _fixture.Driver.Url.Should().Contain("/Account/Login");
    }

    [Fact]
    [Trait("TestCase", "TC03")]
    public void StudentList_AdminAddsStudent_SearchFindsStudent()
    {
        LoginAsAdmin();
        var code = $"UIT{DateTime.UtcNow:MMddHHmmssfff}";
        var email = $"{code.ToLowerInvariant()}@example.com";
        var list = new StudentListPage(_fixture.Driver);
        list.Open(_fixture.Configuration.BaseUrl);
        list.AddStudent(new StudentFormData(
            code, "UI Test Student", "2000-01-15", "Other", "2026", "Software Engineering",
            "0900000000", "UI Test Address", email, "Student@123"));
        list.Search(code);

        list.ContainsStudent(code).Should().BeTrue();
    }

    [Fact]
    [Trait("TestCase", "TC10")]
    public void AdminUrl_LoggedInStudent_RedirectsToAccessDenied()
    {
        var login = new LoginPage(_fixture.Driver).Open(_fixture.Configuration.BaseUrl);
        login.Login(_fixture.Configuration.Student.Email, _fixture.Configuration.Student.Password);

        _fixture.Driver.Navigate().GoToUrl($"{_fixture.Configuration.BaseUrl.TrimEnd('/')}/Student");
        new WebDriverWait(_fixture.Driver, TimeSpan.FromSeconds(10))
            .Until(driver => driver.Url.Contains("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase));

        _fixture.Driver.PageSource.Should().Contain("403");
    }

    private void LoginAsAdmin()
    {
        var login = new LoginPage(_fixture.Driver).Open(_fixture.Configuration.BaseUrl);
        login.Login(_fixture.Configuration.Admin.Email, _fixture.Configuration.Admin.Password);
        new WebDriverWait(_fixture.Driver, TimeSpan.FromSeconds(10))
            .Until(driver => driver.Url.Contains("/Home", StringComparison.OrdinalIgnoreCase));
    }
}
