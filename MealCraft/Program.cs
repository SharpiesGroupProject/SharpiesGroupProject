using MealCraft.Components;
using MealCraft.Data;
using MealCraft.Models;
using MealCraft.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Configure forwarded headers when running behind
// the MealCraft production reverse proxy.
var useForwardedHeaders = builder.Configuration
    .GetValue<bool>("ReverseProxy:Enabled");

if (useForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto;

        options.ForwardLimit = 1;
    });
}

if (!builder.Environment.IsDevelopment())
{
    Microsoft.AspNetCore.Hosting.StaticWebAssets.StaticWebAssetsLoader.UseStaticWebAssets(
        builder.Environment,
        builder.Configuration);
}

// Factory (also registers a scoped context) so Blazor
// Server components get short-lived contexts.
//
// Configure SQLite using an environment-specific connection string.
// Store the production database outside the published application directory.
//
// Azure App Service:
// Data Source=/home/data/mealcraft.db
//
// Personal Azure Linux VM:
// Data Source=/var/lib/mealcraft/data/mealcraft.db
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=mealcraft.db";

var databaseFile = new SqliteConnectionStringBuilder(connectionString).DataSource;
var databaseDirectory = string.IsNullOrEmpty(databaseFile) ? null : Path.GetDirectoryName(Path.GetFullPath(databaseFile));
if (!string.IsNullOrEmpty(databaseDirectory))
{
    Directory.CreateDirectory(databaseDirectory);
}

builder.Services.AddDbContextFactory<MealCraftDbContext>(options =>
    options.UseSqlite(connectionString, sqliteOptions =>
        sqliteOptions.UseQuerySplittingBehavior(
            QuerySplittingBehavior.SplitQuery)));

// Configure ASP.NET Core Identity.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<MealCraftDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();

// Revalidate Identity authentication cookies on each request.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

// Configure authentication and authorization.
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.LogoutPath = "/logout";
    options.AccessDeniedPath = "/login";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Configure persistent ASP.NET Core Data Protection keys
// when a storage location is provided.
var dataProtectionKeyPath = builder.Configuration[
    "DataProtection:KeyPath"];

if (!string.IsNullOrWhiteSpace(dataProtectionKeyPath))
{
    Directory.CreateDirectory(dataProtectionKeyPath);

    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(
            new DirectoryInfo(dataProtectionKeyPath))
        .SetApplicationName("MealCraft");
}

// Register the email service
builder.Services.AddHttpClient<IEmailService, BrevoEmailService>();

// Register the account deletion service.
builder.Services.AddScoped<AccountDeletionService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Revalidate authentication for active Blazor Server sessions.
builder.Services.AddScoped<
    AuthenticationStateProvider,
    IdentityRevalidatingAuthenticationStateProvider>();

// Validate authenticated sessions before protected operations.
builder.Services.AddScoped<UserSessionService>();

var app = builder.Build();

// Development-only Demo User password restoration command.
if (args.Contains(
    "--restore-demo-password",
    StringComparer.OrdinalIgnoreCase))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine(
            "Demo User password restoration is only allowed in Development.");

        Environment.ExitCode = 1;
        return;
    }

    await using var scope = app.Services.CreateAsyncScope();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var restored = await DemoUserPasswordRestorer.RestoreAsync(
        userManager,
        app.Configuration,
        app.Environment);

    Environment.ExitCode = restored ? 0 : 1;

    return;
}

// Development-only Demo User username restoration command.
if (args.Contains(
    "--restore-demo-username",
    StringComparer.OrdinalIgnoreCase))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine(
            "Demo User username restoration is only allowed in Development.");

        Environment.ExitCode = 1;
        return;
    }

    await using var scope = app.Services.CreateAsyncScope();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var restored = await DemoUserUsernameRestorer.RestoreAsync(
        userManager,
        app.Environment);

    Environment.ExitCode = restored ? 0 : 1;

    return;
}

// Database seeding functionality.
await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<MealCraftDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    // Read the DemoUser password from configuration (User Secrets in Development).
    var demoPassword = app.Configuration["DemoUser:Password"];
    // Migrations always run; demo data is only seeded in Development.
    await DbSeeder.SeedAsync(dbContext, userManager, demoPassword, seedDemoData: app.Environment.IsDevelopment());
}

// Configure the HTTP request pipeline.

// Process forwarded headers before HTTPS redirection,
// authentication, and other request processing.
if (useForwardedHeaders)
{
    app.UseForwardedHeaders();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Protect password reset pages from caching
// and referrer information leakage.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/reset-password") ||
        context.Request.Path.StartsWithSegments("/forgot-password"))
    {
        context.Response.Headers["Cache-Control"] = "no-store";
        context.Response.Headers["Pragma"] = "no-cache";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    await next(context);
});

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapPost("/logout", async (
    HttpContext context,
    IAntiforgery antiforgery,
    SignInManager<ApplicationUser> signInManager) =>
{
    await antiforgery.ValidateRequestAsync(context);
    await signInManager.SignOutAsync();

    return Results.LocalRedirect("/?logoutSuccess=true");
});

app.Run();
