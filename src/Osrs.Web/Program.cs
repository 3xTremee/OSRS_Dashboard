using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Osrs.Web;
using Osrs.Web.Components;
using Osrs.Web.Data;
using Osrs.Web.Features.Sync;
using Osrs.Web.Features.Tracking;

// Same number format on every machine, whatever language Windows uses.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-GB");

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

var connection = builder.Configuration.GetConnectionString("Companion");
if (string.IsNullOrWhiteSpace(connection))
{
    Console.Error.WriteLine("No database is configured. Create src/Osrs.Web/appsettings.Local.json as described in docs/setup.md.");
    return 1;
}

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddDbContextFactory<CompanionDb>(options => options.UseNpgsql(connection));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TrackingService>();
builder.Services.AddSingleton<SyncService>();
builder.Services.AddHostedService<SyncWorker>();
builder.Services.AddExternalApi<HiscoresClient>(HiscoresClient.BaseAddress);
builder.Services.AddExternalApi<PricesClient>(PricesClient.BaseAddress);
builder.Services.AddTransient<IHiscoresClient>(s => s.GetRequiredService<HiscoresClient>());
builder.Services.AddTransient<IPricesClient>(s => s.GetRequiredService<PricesClient>());

var app = builder.Build();

app.UseSameOriginOnly();
if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

try
{
    await using var db = await app.Services.GetRequiredService<IDbContextFactory<CompanionDb>>().CreateDbContextAsync();
    var updates = (await db.Database.GetPendingMigrationsAsync()).ToList();
    if (updates.Count > 0)
        app.Logger.LogInformation("Updating the database: {Updates}", string.Join(", ", updates));
    await db.Database.MigrateAsync();
    app.Logger.LogInformation("Database is ready");
}
catch (NpgsqlException e)
{
    app.Logger.LogCritical(e, "The database couldn't be opened or updated");
    Console.Error.WriteLine($"Couldn't open the PostgreSQL database: {e.Message}");
    Console.Error.WriteLine("Check that PostgreSQL is running and that appsettings.Local.json is correct. See docs/setup.md.");
    return 1;
}

app.Run();
return 0;
