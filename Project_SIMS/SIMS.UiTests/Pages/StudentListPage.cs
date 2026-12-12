using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SIMS.UiTests.Pages;

public sealed class StudentListPage
{
    private readonly IWebDriver _driver;
    private readonly WebDriverWait _wait;

    public StudentListPage(IWebDriver driver, TimeSpan? timeout = null)
    {
        _driver = driver;
        _wait = new WebDriverWait(driver, timeout ?? TimeSpan.FromSeconds(10));
    }

    public void Open(string baseUrl)
    {
        _driver.Navigate().GoToUrl($"{baseUrl.TrimEnd('/')}/Student");
        WaitForStudentTableOrEmptyState();
    }

    public void AddStudent(StudentFormData student)
    {
        _driver.FindElement(By.CssSelector("a[href*='/Student/Create']")).Click();
        _wait.Until(driver => driver.FindElement(By.Id("StudentCode")));
        Set("StudentCode", student.StudentCode);
        Set("FullName", student.FullName);
        Set("DateOfBirth", student.DateOfBirth);
        new SelectElement(_driver.FindElement(By.Id("Gender"))).SelectByValue(student.Gender);
        Set("EnrollmentYear", student.EnrollmentYear);
        Set("Major", student.Major);
        Set("PhoneNumber", student.PhoneNumber);
        Set("Address", student.Address);
        Set("Email", student.Email);
        Set("Password", student.Password);
        _driver.FindElement(By.CssSelector("form button[type='submit']")).Click();
        _wait.Until(driver => driver.Url.Contains("/Student", StringComparison.OrdinalIgnoreCase)
            && !driver.Url.Contains("/Create", StringComparison.OrdinalIgnoreCase));
    }

    public void Search(string value)
    {
        var search = _wait.Until(driver => driver.FindElement(By.Name("search")));
        search.Clear();
        search.SendKeys(value);
        _driver.FindElement(By.CssSelector("form button[type='submit']")).Click();
        WaitForStudentTableOrEmptyState();
    }

    public bool ContainsStudent(string studentCode) =>
        _wait.Until(driver => driver.FindElements(By.CssSelector("tbody tr"))
            .Any(row => row.Text.Contains(studentCode, StringComparison.OrdinalIgnoreCase)));

    private void Set(string id, string value) => _driver.FindElement(By.Id(id)).SendKeys(value);

    private void WaitForStudentTableOrEmptyState() =>
        _wait.Until(driver => driver.FindElements(By.CssSelector("tbody tr, .text-muted")).Any());
}

public sealed record StudentFormData(
    string StudentCode,
    string FullName,
    string DateOfBirth,
    string Gender,
    string EnrollmentYear,
    string Major,
    string PhoneNumber,
    string Address,
    string Email,
    string Password);
