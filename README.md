# BikeRent — прокат велосипедів

Курсова робота з дисципліни «Компоненти програмної інженерії. Частина 4. Якість та тестування ПЗ».
Виконав: Радович Іван Русланович, група КП-41, КПІ ім. Ігоря Сікорського, 2026.

Вебзастосунок на ASP.NET Core MVC (.NET 10) для пункту прокату: каталог велосипедів, клієнти, видача та повернення велосипедів з розрахунком вартості.

## Структура

```
BikeRent.sln
src/BikeRent.Web/            MVC-застосунок
  Models/                    Bike, Customer, Rental, enum-и, ViewModels
  Data/                      AppDbContext (EF Core + SQLite), DbSeeder, репозиторії
  Services/                  бізнес-логіка: PricingService, RentalService, BikeService, CustomerService
  Controllers/               Home, Bikes, Customers, Rentals
  Views/                     Razor-сторінки
tests/BikeRent.UnitTests/    модульні тести: xUnit + Moq (59 тест-методів, 73 прогони)
tests/BikeRent.UiTests/      UI-тести: NUnit + Selenium WebDriver (13 тестів)
```

## Бізнес-логіка (9 фіч)

| № | Фіча | Обмеження |
|---|------|-----------|
| Ф1 | Розрахунок вартості оренди | тариф × години, тривалість 1–72 год |
| Ф2 | Знижка постійного клієнта | 10 % з 5-ї завершеної оренди |
| Ф3 | Штраф за прострочення | кожна зайва година — тариф × 1,5 |
| Ф4 | Перевірка доступності велосипеда | видається лише «Доступний» |
| Ф5 | Ліміт активних оренд | не більше 2 на клієнта |
| Ф6 | Вікові обмеження | від 14 років; електровелосипед — від 18 |
| Ф7 | Технічне обслуговування | після 10 оренд — автоматично «На обслуговуванні» |
| Ф8 | Формат і унікальність телефону | +380XXXXXXXXX, без дублікатів |
| Ф9 | Захист від видалення | не можна видалити велосипед/клієнта з активною орендою |

## Запуск застосунку

```bash
cd src/BikeRent.Web
dotnet run --launch-profile http
```

Застосунок відкривається на http://localhost:5080. База `bikerent.db` (SQLite) створюється автоматично з початковими даними.

## Модульні тести

```bash
dotnet test tests/BikeRent.UnitTests
```

## UI-тести (Selenium)

1. Запустіть застосунок (див. вище) і не закривайте його.
2. В іншому терміналі:

```bash
dotnet test tests/BikeRent.UiTests
```

Потрібен Google Chrome; драйвер завантажує Selenium Manager автоматично.
Інша адреса застосунку — змінна середовища `BIKERENT_URL`, запуск без вікна браузера — `HEADLESS=1`.
Якщо UI-тест падає, скріншот сторінки зберігається в `bin/Debug/net10.0/Screenshots/`.

## Демонстрація: тести ловлять навмисно внесені помилки

| № | Що зламати | Який тест впаде |
|---|------------|-----------------|
| 1 | `Services/RentalService.cs`: у перевірці ліміту `activeRentals >= BusinessRules.MaxActiveRentalsPerCustomer` замінити `>=` на `>` | `RentalServiceTests.StartRental_CustomerHasTwoActiveRentals_ThrowsLimitError` |
| 2 | `Services/PricingService.cs`, `CalculateTotal`: застосувати знижку до суми з штрафом: `return Math.Round((baseCost + penalty) * (1 - discountPercent / 100m), 2, MidpointRounding.AwayFromZero);` | `PricingServiceTests.CalculateTotal_DiscountAndPenalty_DiscountAppliesOnlyToBaseCost` |
| 3 | `Services/BusinessRules.cs`: `LatePenaltyMultiplier = 2m` замість `1.5m` | UI: `ComplexScenarioTests.LateReturn_FourHoursInsteadOfTwo_PenaltyAddedToTotal` (і модульний `CalculatePenalty_TwoHoursLate_...`) |

Після демонстрації поверніть код до початкового стану.
