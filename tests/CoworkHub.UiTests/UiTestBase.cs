using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace CoworkHub.UiTests;

/// <summary>
/// Базовий клас UI-тестів. Для кожного тесту: скидання бази, новий ChromeDriver, явні очікування
/// WebDriverWait (10 с, без Thread.Sleep і без неявних очікувань). Після тесту браузер закривається.
/// Режим без вікна за замовчуванням; HEADED=1 показує вікно браузера.
/// </summary>
[Collection("ui")]
public abstract class UiTestBase : IDisposable, UiActions
{
    protected readonly AppServerFixture App;
    protected readonly IWebDriver Driver;
    protected readonly WebDriverWait Wait;

    protected UiTestBase(AppServerFixture app)
    {
        App = app;
        App.ResetDatabaseAsync().GetAwaiter().GetResult();

        // Окремий Chrome for Testing (Selenium Manager завантажує його сам), а не браузер користувача.
        if (Environment.GetEnvironmentVariable("USE_LOCAL_CHROME") != "1")
            Environment.SetEnvironmentVariable("SE_FORCE_BROWSER_DOWNLOAD", "true");

        var options = new ChromeOptions();
        if (Environment.GetEnvironmentVariable("HEADED") != "1")
            options.AddArgument("--headless=new");
        options.AddArgument("--window-size=1280,1000");
        options.AddArgument("--lang=uk-UA");
        options.AddArgument("--no-first-run");

        Driver = new ChromeDriver(options);
        Driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
        Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(10));
        // Виправлення дефекту №3 (у тестах): під час перезавантаження сторінки Chrome інколи повертає
        // UnknownErrorException «Node ... does not belong to the document» — це теж «застарілий» елемент.
        Wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException),
            typeof(UnknownErrorException));
    }

    protected BookingForm NewBooking()
    {
        Open("/Bookings/Create");
        Visible(By.Id("booking-form"));
        return new BookingForm(this);
    }

    protected void Open(string path) => Driver.Navigate().GoToUrl(App.BaseUrl + path);

    protected IWebElement Visible(By by) => Wait.Until(d =>
    {
        var el = d.FindElement(by);
        return el.Displayed ? el : null;
    })!;

    public void Click(By by) => Wait.Until(d =>
    {
        var el = d.FindElement(by);
        if (!el.Displayed || !el.Enabled) return false;
        el.Click();
        return true;
    });

    /// <summary>Натискає кнопку відправки форми і чекає, поки стара сторінка зникне (POST → нова сторінка).</summary>
    public void Submit(By button)
    {
        var oldPage = Driver.FindElement(By.TagName("html"));
        Click(button);
        Wait.Until(d =>
        {
            try
            {
                _ = oldPage.Enabled;
                return false;
            }
            catch (WebDriverException)
            {
                return true; // StaleElementReference або «Node ... does not belong to the document»
            }
        });
    }

    public void Type(By by, string text)
    {
        var el = Visible(by);
        el.Clear();
        el.SendKeys(text);
    }

    public void SelectText(By by, string text) => new SelectElement(Visible(by)).SelectByText(text, partialMatch: true);

    public void SelectValue(By by, string value) => new SelectElement(Visible(by)).SelectByValue(value);

    /// <summary>Поле type=date приймає значення через JavaScript у форматі yyyy-MM-dd (незалежно від локалі браузера).</summary>
    public void SetDate(By by, string isoDate)
    {
        var el = Visible(by);
        ((IJavaScriptExecutor)Driver).ExecuteScript(
            "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change'));", el, isoDate);
    }

    /// <summary>Чекає, поки текст елемента міститиме очікуваний фрагмент; повертає повний текст.</summary>
    protected string WaitText(By by, string fragment)
    {
        string last = "";
        try
        {
            return Wait.Until(d =>
            {
                last = d.FindElement(by).Text;
                return last.Contains(fragment) ? last : null;
            })!;
        }
        catch (WebDriverTimeoutException)
        {
            throw new Xunit.Sdk.XunitException($"Очікували текст «{fragment}» в {by}, отримали «{last}». URL: {Driver.Url}");
        }
    }

    protected void WaitUrlContains(string fragment) => Wait.Until(d => d.Url.Contains(fragment));

    protected int Count(By by) => Driver.FindElements(by).Count;

    protected void Screenshot(string name)
    {
        var dir = Path.Combine(AppServerFixture.FindSolutionRoot(), "tests", "CoworkHub.UiTests", "screenshots");
        Directory.CreateDirectory(dir);
        ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(Path.Combine(dir, name + ".png"));
    }

    public void Dispose()
    {
        Driver.Quit();
        Driver.Dispose();
        GC.SuppressFinalize(this);
    }
}
