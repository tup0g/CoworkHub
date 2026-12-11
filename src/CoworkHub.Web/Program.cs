using System.Globalization;
using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Services;
using CoworkHub.Web.Data;
using CoworkHub.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;

// Єдиний формат чисел і дат незалежно від мови системи (крапка в десяткових числах).
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Виправлення дефекту №2: стандартні повідомлення прив'язки моделі англійською замінено на українські.
    var m = options.ModelBindingMessageProvider;
    m.SetAttemptedValueIsInvalidAccessor((value, field) => $"Поле «{field}» має бути числом (введено «{value}»)");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Значення «{value}» має бути числом");
    m.SetValueIsInvalidAccessor(value => $"Значення «{value}» некоректне");
    m.SetValueMustNotBeNullAccessor(_ => "Поле обов'язкове для заповнення");
    m.SetMissingBindRequiredValueAccessor(field => $"Не вказано значення для поля «{field}»");
    m.SetMissingKeyOrValueAccessor(() => "Не вказано значення");
    m.SetValueMustBeANumberAccessor(field => $"Поле «{field}» має бути числом");
    m.SetUnknownValueIsInvalidAccessor(field => $"Некоректне значення поля «{field}»");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Некоректне значення");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Значення має бути числом");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "Порожній запит");
});
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=coworkhub.db"));

var fixedNow = builder.Configuration["Clock:FixedNow"];
if (DateTime.TryParse(fixedNow, CultureInfo.InvariantCulture, DateTimeStyles.None, out var now))
    builder.Services.AddSingleton<IClock>(new FixedClock(now));
else
    builder.Services.AddSingleton<IClock, SystemClock>();

builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<INotificationService, LogNotificationService>();
builder.Services.AddSingleton<PriceCalculator>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<RoomService>();
builder.Services.AddScoped<MemberService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.Initialize(db, scope.ServiceProvider.GetRequiredService<IClock>());
}

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");

app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
app.UseStaticFiles();
app.UseRouting();

// Службовий ендпоінт лише для UI-тестів: повертає базу до початкового стану.
if (app.Configuration.GetValue<bool>("TestApi:Enabled"))
{
    app.MapPost("/__test/reset", (AppDbContext db, IClock clock) =>
    {
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        SeedData.Initialize(db, clock);
        return Results.Ok("reset");
    });
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
