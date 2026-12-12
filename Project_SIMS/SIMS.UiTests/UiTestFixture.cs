using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace SIMS.UiTests;

public sealed class UiTestFixture : IDisposable
{
    public UiTestConfiguration Configuration { get; } = UiTestConfiguration.Load();
    public IWebDriver Driver { get; }

    public UiTestFixture()
    {
        var options = new ChromeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--window-size=1440,1200");
        Driver = new ChromeDriver(options);
    }

    public void Dispose() => Driver.Quit();
}

[CollectionDefinition("UI", DisableParallelization = true)]
public sealed class UiTestCollection : ICollectionFixture<UiTestFixture>;
