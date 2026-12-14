using OpenQA.Selenium;

namespace BikeRent.UiTests
{
    [TestFixture]
    public class ComplexScenarioTests : UiTestBase
    {
        [Test]
        public void FullRentalCycle_RentAndReturnOnTime_CostCalculatedAndBikeFreed()
        {
            var bikeId = CreateBike(Unique("Cycle Bike"), "Міський", 60);
            var customerId = CreateCustomer(Unique("Повний Цикл"), new DateTime(1990, 6, 1));
            Open("/Rentals/Create");
            SelectValue("CustomerId", customerId);
            SelectValue("BikeId", bikeId);
            Fill("PlannedHours", "3");
            Wait.Until(d => d.FindElement(By.Id("cost-preview")).Text == "180,00 грн");
            Driver.FindElement(By.Id("start-rental")).Click();
            WaitForUrl("/Rentals/Details/");
            Assert.That(WaitVisible(By.Id("alert-success")).Text, Does.Contain("Оренду оформлено"));
            Assert.That(TextOf("rental-status"), Is.EqualTo("Активна"));
            Assert.That(TextOf("estimated-cost"), Is.EqualTo("180,00 грн"));
            var rentalUrl = Driver.Url;
            Driver.FindElement(By.Id("rental-bike")).Click();
            WaitForUrl($"/Bikes/Details/{bikeId}");
            Assert.That(TextOf("bike-status"), Is.EqualTo("В оренді"));
            Assert.That(Driver.FindElements(By.Id("rent-bike")), Is.Empty, "Кнопки видачі не має бути");
            Driver.Navigate().GoToUrl(rentalUrl);
            WaitVisible(By.Id("return-bike")).Click();
            WaitForUrl("/Rentals/Return/");
            Fill("ActualHours", "3");
            Driver.FindElement(By.Id("confirm-return")).Click();
            Assert.That(WaitVisible(By.Id("alert-success")).Text, Does.Contain("До сплати: 180,00 грн"));
            Assert.That(TextOf("rental-status"), Is.EqualTo("Завершена"));
            Assert.That(TextOf("base-cost"), Is.EqualTo("180,00 грн"));
            Assert.That(TextOf("penalty"), Is.EqualTo("0,00 грн"));
            Assert.That(TextOf("total-cost"), Is.EqualTo("180,00 грн"));
            Open($"/Bikes/Details/{bikeId}");
            Assert.That(TextOf("bike-status"), Is.EqualTo("Доступний"));
            Assert.That(TextOf("bike-service-counter"), Does.StartWith("1 з 10"));
        }
        [Test]
        public void LateReturn_FourHoursInsteadOfTwo_PenaltyAddedToTotal()
        {
            var bikeId = CreateBike(Unique("Late Bike"), "Міський", 40);
            var customerId = CreateCustomer(Unique("Запізнілий Клієнт"), new DateTime(1985, 2, 20));
            var rentalId = StartRental(customerId, bikeId, 2);
            Open($"/Rentals/Details/{rentalId}");
            WaitVisible(By.Id("return-bike")).Click();
            WaitForUrl($"/Rentals/Return/{rentalId}");
            Assert.That(TextOf("return-planned"), Is.EqualTo("2"));
            Fill("ActualHours", "4");
            Driver.FindElement(By.Id("confirm-return")).Click();
            WaitVisible(By.Id("alert-success"));
            Assert.That(TextOf("actual-hours"), Is.EqualTo("4 год"));
            Assert.That(TextOf("base-cost"), Is.EqualTo("80,00 грн"));
            Assert.That(TextOf("discount"), Is.EqualTo("0%"));
            Assert.That(TextOf("penalty"), Is.EqualTo("120,00 грн"));
            Assert.That(TextOf("total-cost"), Is.EqualTo("200,00 грн"));
            Open("/Rentals?status=Completed");
            var row = WaitVisible(By.CssSelector($"tr.rental-row[data-rental-id='{rentalId}']"));
            Assert.That(row.FindElement(By.CssSelector(".rental-total")).Text, Is.EqualTo("200,00 грн"));
            Assert.That(row.FindElement(By.CssSelector(".rental-status")).Text, Is.EqualTo("Завершена"));
        }
        [Test]
        public void ActiveRentalLimit_ThirdRentalRejected_AllowedAfterReturn()
        {
            var bike1 = CreateBike(Unique("Limit A"), "Міський", 30);
            var bike2 = CreateBike(Unique("Limit B"), "Міський", 30);
            var bike3 = CreateBike(Unique("Limit C"), "Гірський", 30);
            var customerId = CreateCustomer(Unique("Ліміт Клієнт"), new DateTime(1995, 8, 8));
            var firstRental = StartRental(customerId, bike1, 1);
            StartRental(customerId, bike2, 1);
            Open("/Rentals/Create");
            SelectValue("CustomerId", customerId);
            SelectValue("BikeId", bike3);
            Fill("PlannedHours", "1");
            Driver.FindElement(By.Id("start-rental")).Click();
            var summary = WaitVisible(By.Id("validation-summary"));
            Assert.That(summary.Text, Does.Contain("Клієнт уже має 2 активні оренди"));
            Assert.That(Driver.Url, Does.Not.Contain("/Rentals/Details/"));
            Open($"/Bikes/Details/{bike3}");
            Assert.That(TextOf("bike-status"), Is.EqualTo("Доступний"));
            ReturnRental(firstRental, 1);
            Open("/Rentals/Create");
            SelectValue("CustomerId", customerId);
            SelectValue("BikeId", bike3);
            Fill("PlannedHours", "1");
            Driver.FindElement(By.Id("start-rental")).Click();
            WaitForUrl("/Rentals/Details/");
            Assert.That(TextOf("rental-status"), Is.EqualTo("Активна"));
            Assert.That(Driver.FindElement(By.Id("rental-bike")).GetDomAttribute("href"), Does.EndWith($"/Bikes/Details/{bike3}"));
        }
        [Test]
        public void ElectricBike_CustomerAged16_RejectedButCityBikeAllowed()
        {
            var eBikeId = CreateBike(Unique("E-Bike"), "Електро", 150);
            var cityBikeId = CreateBike(Unique("Teen City"), "Міський", 50);
            var teenId = CreateCustomer(Unique("Підліток Тест"), DateTime.Today.AddYears(-16));
            Open("/Rentals/Create");
            SelectValue("CustomerId", teenId);
            SelectValue("BikeId", eBikeId);
            Fill("PlannedHours", "2");
            Wait.Until(d => d.FindElement(By.Id("cost-preview")).Text == "300,00 грн");
            Driver.FindElement(By.Id("start-rental")).Click();
            var summary = WaitVisible(By.Id("validation-summary"));
            Assert.That(summary.Text, Does.Contain("Електровелосипед можна орендувати лише з 18 років"));
            SelectValue("BikeId", cityBikeId);
            Driver.FindElement(By.Id("start-rental")).Click();
            WaitForUrl("/Rentals/Details/");
            Assert.That(TextOf("rental-status"), Is.EqualTo("Активна"));
            Assert.That(Driver.FindElement(By.Id("rental-bike")).GetDomAttribute("href"), Does.EndWith($"/Bikes/Details/{cityBikeId}"));
            Open($"/Bikes/Details/{eBikeId}");
            Assert.That(TextOf("bike-status"), Is.EqualTo("Доступний"));
            Open($"/Customers/Details/{teenId}");
            Assert.That(TextOf("customer-age"), Is.EqualTo("16"));
        }
        [Test]
        public void DeleteCustomer_WithActiveRental_BlockedUntilBikeReturned()
        {
            var name = Unique("Видалення Клієнт");
            var bikeId = CreateBike(Unique("Delete Guard"), "Міський", 45);
            var customerId = CreateCustomer(name, new DateTime(1992, 11, 30));
            var rentalId = StartRental(customerId, bikeId, 1);
            Open($"/Customers/Details/{customerId}");
            Driver.FindElement(By.Id("delete-customer")).Click();
            WaitForUrl($"/Customers/Delete/{customerId}");
            Assert.That(TextOf("delete-name"), Is.EqualTo(name));
            Driver.FindElement(By.Id("confirm-delete")).Click();
            Assert.That(WaitVisible(By.Id("alert-error")).Text, Does.Contain("активна оренда"));
            Assert.That(Driver.Url, Does.Contain($"/Customers/Details/{customerId}"));
            ReturnRental(rentalId, 1);
            Open($"/Customers/Delete/{customerId}");
            Driver.FindElement(By.Id("confirm-delete")).Click();
            Assert.That(WaitVisible(By.Id("alert-success")).Text, Does.Contain("видалено"));
            Open("/Customers?search=" + Uri.EscapeDataString(name));
            Assert.That(WaitVisible(By.Id("no-customers")).Displayed, Is.True);
        }
        [Test]
        public void LoyalCustomer_AfterFiveCompletedRentals_GetsTenPercentDiscount()
        {
            var bikeId = CreateBike(Unique("Loyal Bike"), "Міський", 50);
            var customerId = CreateCustomer(Unique("Постійний Клієнт"), new DateTime(1988, 4, 4));
            for (var i = 0; i < 5; i++)
            {
                var id = StartRental(customerId, bikeId, 1);
                ReturnRental(id, 1);
            }
            Open($"/Customers/Details/{customerId}");
            Assert.That(TextOf("customer-completed"), Is.EqualTo("5"));
            Assert.That(WaitVisible(By.Id("loyalty-badge")).Text, Does.Contain("знижка 10%"));
            var sixth = StartRental(customerId, bikeId, 2);
            ReturnRental(sixth, 2);
            Assert.That(TextOf("base-cost"), Is.EqualTo("100,00 грн"));
            Assert.That(TextOf("discount"), Is.EqualTo("10%"));
            Assert.That(TextOf("total-cost"), Is.EqualTo("90,00 грн"));
        }
    }
}
