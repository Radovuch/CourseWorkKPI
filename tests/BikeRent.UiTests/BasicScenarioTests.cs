using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
namespace BikeRent.UiTests
{
    [TestFixture]
    public class BasicScenarioTests : UiTestBase
    {
        [Test]
        public void HomePage_OpenAndNavigate_ShowsDashboardAndBikeCatalog()
        {
            Open("/");
            Assert.That(Driver.Title, Does.Contain("BikeRent"));
            Assert.That(WaitVisible(By.Id("page-title")).Text, Is.EqualTo("Прокат велосипедів"));
            foreach (var cardId in new[] { "stat-available", "stat-rented", "stat-maintenance", "stat-active-rentals", "stat-customers" })
            {
                Assert.That(int.TryParse(TextOf(cardId), out _), Is.True, $"Картка {cardId} має містити число");
            }
            Driver.FindElement(By.Id("nav-bikes")).Click();
            WaitForUrl("/Bikes");
            Assert.That(WaitVisible(By.Id("page-title")).Text, Is.EqualTo("Велосипеди"));
            Assert.That(Driver.FindElements(By.CssSelector("tr.bike-row")), Is.Not.Empty);
        }
        [Test]
        public void CreateBike_ValidData_ShowsSuccessAndAppearsInCatalog()
        {
            var model = Unique("UI Mountain");

            Open("/Bikes/Create");
            Fill("Model", model);
            Select("Type", "Гірський");
            Fill("HourlyRate", "85");
            Driver.FindElement(By.Id("save-bike")).Click();
            var alert = WaitVisible(By.Id("alert-success"));
            Assert.That(alert.Text, Does.Contain(model));
            var row = FindBikeRow(model);
            Assert.That(row.FindElement(By.CssSelector(".bike-type")).Text, Is.EqualTo("Гірський"));
            Assert.That(row.FindElement(By.CssSelector(".bike-rate")).Text, Is.EqualTo("85 грн/год"));
            Assert.That(row.FindElement(By.CssSelector(".bike-status")).Text, Is.EqualTo("Доступний"));
        }
        [Test]
        public void CreateBike_RateBelowMinimum_ShowsValidationErrorAndDoesNotSave()
        {
            var model = Unique("Cheap Bike");
            Open("/Bikes/Create");
            Fill("Model", model);
            Fill("HourlyRate", "10");
            Driver.FindElement(By.Id("save-bike")).Click();
            var error = WaitForText(By.CssSelector("span[data-valmsg-for='HourlyRate']"));
            Assert.That(error, Is.EqualTo("Тариф має бути від 20 до 500 грн/год"));
            Assert.That(Driver.Url, Does.Contain("/Bikes/Create"));
            Open("/Bikes");
            var models = Driver.FindElements(By.CssSelector("tr.bike-row .bike-model")).Select(e => e.Text);
            Assert.That(models, Does.Not.Contain(model));
        }
        [Test]
        public void CreateCustomer_PhoneWithoutCountryCode_ShowsFormatError()
        {
            var name = Unique("Неправильний Телефон");
            Open("/Customers/Create");
            Fill("FullName", name);
            Fill("Phone", "0671234567");
            SetDate("BirthDate", new DateTime(2000, 5, 10));
            Driver.FindElement(By.Id("save-customer")).Click();
            var error = WaitForText(By.CssSelector("span[data-valmsg-for='Phone']"));
            Assert.That(error, Is.EqualTo("Телефон має бути у форматі +380XXXXXXXXX"));
            Assert.That(Driver.Url, Does.Contain("/Customers/Create"));

            Open("/Customers?search=" + Uri.EscapeDataString(name));
            Assert.That(WaitVisible(By.Id("no-customers")).Text, Is.EqualTo("Клієнтів не знайдено."));
        }
        [Test]
        public void BikeCatalog_FilterByElectricType_ShowsOnlyElectricBikes()
        {
            Open("/Bikes");
            Select("filter-type", "Електро");
            Driver.FindElement(By.Id("apply-filter")).Click();
            WaitForUrl("type=2");
            var types = Driver.FindElements(By.CssSelector("tr.bike-row .bike-type")).Select(e => e.Text).ToList();
            Assert.That(types, Is.Not.Empty);
            Assert.That(types, Is.All.EqualTo("Електро"));
            Assert.That(new SelectElement(Driver.FindElement(By.Id("filter-type"))).SelectedOption.Text, Is.EqualTo("Електро"));
            Assert.That(TextOf("bikes-count"), Is.EqualTo($"Знайдено: {types.Count}"));
        }
        [Test]
        public void DeleteBike_WithoutRentals_RemovedFromCatalog()
        {
            var model = Unique("To Delete");
            var bikeId = CreateBike(model, "Міський", 50);
            FindBikeRow(model).FindElement(By.CssSelector(".btn-delete")).Click();
            WaitForUrl($"/Bikes/Delete/{bikeId}");
            Assert.That(TextOf("delete-model"), Is.EqualTo(model));
            Driver.FindElement(By.Id("confirm-delete")).Click();
            Assert.That(WaitVisible(By.Id("alert-success")).Text, Does.Contain("видалено"));
            Assert.That(Driver.FindElements(By.CssSelector($"tr.bike-row[data-bike-id='{bikeId}']")), Is.Empty);
        }
        [Test]
        public void CustomerSearch_LowerCaseQuery_FindsOnlyThatCustomer()
        {
            var token = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            var name = $"Пошуковий {token} Клієнт";
            CreateCustomer(name, new DateTime(1999, 3, 15));
            var query = $"пошуковий {token.ToLowerInvariant()}";
            Open("/Customers");
            Fill("search", query);
            Driver.FindElement(By.Id("search-btn")).Click();
            WaitForUrl("search=");
            var names = Driver.FindElements(By.CssSelector("tr.customer-row .customer-name")).Select(e => e.Text).ToList();
            Assert.That(names, Has.Count.EqualTo(1));
            Assert.That(names[0], Is.EqualTo(name));
            Assert.That(Driver.FindElement(By.Id("search")).GetDomProperty("value"), Is.EqualTo(query));
        }
    }
}
