using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SIMS.UiTests.Pages;

public sealed class LoginPage
{
    private readonly IWebDriver _driver;
    private readonly WebDriverWait _wait;

    public LoginPage(IWebDriver driver, TimeSpan? timeout = null)
    {
        _driver = driver;
        _wait = new WebDriverWait(driver, timeout ?? TimeSpan.FromSeconds(10));
    }

    public LoginPage Open(string baseUrl)
    {
        _driver.Navigate().GoToUrl($"{baseUrl.TrimEnd('/')}/Account/Login");
        WaitForEmail();
        return this;
    }

    public void Login(string email, string password)
    {
        WaitForEmail().Clear();
        _driver.FindElement(By.Id("Password")).Clear();
        _driver.FindElement(By.Id("Email")).SendKeys(email);
        _driver.FindElement(By.Id("Password")).SendKeys(password);
        _driver.FindElement(By.CssSelector("form button[type='submit']")).Click();
    }

    public bool HasLoginError() =>
        _wait.Until(driver => driver.FindElements(By.CssSelector(".validation-summary-errors, .field-validation-error"))
            .Any(element => element.Displayed));

    private IWebElement WaitForEmail() =>
        _wait.Until(driver => driver.FindElement(By.Id("Email")));
}
