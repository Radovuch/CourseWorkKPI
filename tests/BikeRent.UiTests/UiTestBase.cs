using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace BikeRent.UiTests
{
    public abstract class UiTestBase
    {
        protected static readonly string BaseUrl =
            (Environment.GetEnvironmentVariable("BIKERENT_URL") ?? "http://localhost:5080").TrimEnd('/');
        protected IWebDriver Driver = null!;
        protected WebDriverWait Wait = null!;
        [SetUp]
        public void SetUp()
        {
            var options = new ChromeOptions();
            options.AddArgument("--window-size=1400,1000");
            options.AddArgument("--lang=uk");
            if (Environment.GetEnvironmentVariable("HEADLESS") == "1")
                options.AddArgument("--headless=new");
            Driver = new ChromeDriver(options);
            Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(10));
            Wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        }
        [TearDown]
        public void TearDown()
        {
            try
            {
                if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
                {
                    var dir = Path.Combine(TestContext.CurrentContext.WorkDirectory, "Screenshots");
                    Directory.CreateDirectory(dir);
                    var file = Path.Combine(dir, $"{TestContext.CurrentContext.Test.Name}.png");
                    ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(file);
                    TestContext.AddTestAttachment(file);
                }
            }
            finally
            {
                Driver.Quit();
                Driver.Dispose();
            }
        }

        protected void Open(string path) => Driver.Navigate().GoToUrl(BaseUrl + path);
        protected IWebElement WaitVisible(By by) =>
            Wait.Until(d =>
            {
                var element = d.FindElement(by);
                return element.Displayed ? element : null;
            })!;
        protected string WaitForText(By by) =>
            Wait.Until(d =>
            {
                var text = d.FindElement(by).Text.Trim();
                return text.Length > 0 ? text : null;
            })!;

        protected void WaitForUrl(string fragment) => Wait.Until(d => d.Url.Contains(fragment));
        protected string TextOf(string id) => Driver.FindElement(By.Id(id)).Text.Trim();
        protected void Fill(string id, string value)
        {
            var input = Driver.FindElement(By.Id(id));
            input.Clear();
            input.SendKeys(value);
        }
        protected void SetDate(string id, DateTime date) =>
            ((IJavaScriptExecutor)Driver).ExecuteScript(
                "arguments[0].value = arguments[1];", Driver.FindElement(By.Id(id)), date.ToString("yyyy-MM-dd"));

        protected void Select(string id, string visibleText) =>
            new SelectElement(Driver.FindElement(By.Id(id))).SelectByText(visibleText);

        protected void SelectValue(string id, int value) =>
            new SelectElement(Driver.FindElement(By.Id(id))).SelectByValue(value.ToString());

        protected static string Unique(string prefix) =>
            $"{prefix} {Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        protected static string UniquePhone() =>
            "+380" + Random.Shared.Next(100_000_000, 999_999_999);

        protected static int IdFromUrl(string url) =>
            int.Parse(url.Split('?')[0].TrimEnd('/').Split('/').Last());

        protected IWebElement FindBikeRow(string model) =>
            Wait.Until(d => d.FindElements(By.CssSelector("tr.bike-row"))
                .FirstOrDefault(r => r.FindElement(By.CssSelector(".bike-model")).Text == model))!;
        protected int CreateBike(string model, string typeText, int rate)
        {
            Open("/Bikes/Create");
            Fill("Model", model);
            Select("Type", typeText);
            Fill("HourlyRate", rate.ToString());
            Driver.FindElement(By.Id("save-bike")).Click();
            WaitVisible(By.Id("alert-success"));
            return int.Parse(FindBikeRow(model).GetDomAttribute("data-bike-id")!);
        }
        protected int CreateCustomer(string fullName, DateTime birthDate)
        {
            Open("/Customers/Create");
            Fill("FullName", fullName);
            Fill("Phone", UniquePhone());
            SetDate("BirthDate", birthDate);
            Driver.FindElement(By.Id("save-customer")).Click();
            WaitForUrl("/Customers/Details/");
            return IdFromUrl(Driver.Url);
        }
        protected int StartRental(int customerId, int bikeId, int hours)
        {
            Open($"/Rentals/Create?customerId={customerId}&bikeId={bikeId}");
            Fill("PlannedHours", hours.ToString());
            Driver.FindElement(By.Id("start-rental")).Click();
            WaitForUrl("/Rentals/Details/");
            return IdFromUrl(Driver.Url);
        }
        protected void ReturnRental(int rentalId, int actualHours)
        {
            Open($"/Rentals/Return/{rentalId}");
            Fill("ActualHours", actualHours.ToString());
            Driver.FindElement(By.Id("confirm-return")).Click();
            WaitVisible(By.Id("alert-success"));
        }
    }
}
