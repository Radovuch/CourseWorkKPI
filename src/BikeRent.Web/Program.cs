using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using BikeRent.Web.Data;
using BikeRent.Web.Data.Repositories;
using BikeRent.Web.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => $"Поле «{field}» має бути числом.");
    messages.SetValueMustNotBeNullAccessor(field => $"Поле «{field}» обов'язкове.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Значення «{value}» недопустиме для поля «{field}».");
    messages.SetMissingBindRequiredValueAccessor(field => $"Не вказано значення поля «{field}».");
    messages.SetUnknownValueIsInvalidAccessor(field => $"Недопустиме значення поля «{field}».");
});
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("BikeRent")));
builder.Services.AddScoped<IBikeRepository, EfBikeRepository>();
builder.Services.AddScoped<ICustomerRepository, EfCustomerRepository>();
builder.Services.AddScoped<IRentalRepository, EfRentalRepository>();
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IBikeService, BikeService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRentalService, RentalService>();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    DbSeeder.Seed(db);
}

var culture = new CultureInfo("uk-UA");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = new[] { culture },
    SupportedUICultures = new[] { culture }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
