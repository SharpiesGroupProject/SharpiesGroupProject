using MealCraft.Components;
using MealCraft.Data;
using MealCraft.Models;
using MealCraft.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Antiforgery;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    Microsoft.AspNetCore.Hosting.StaticWebAssets.StaticWebAssetsLoader.UseStaticWebAssets(
        builder.Environment,
        builder.Configuration);
}

// Factory (also registers a scoped context) so Blazor Server components get short-lived contexts.
// Configure SQLite database. In Azure, set the "Default" connection string to a path under
// /home (e.g. "Data Source=/home/data/mealcraft.db") so the database survives deployments.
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
// Register the email service
builder.Services.AddHttpClient<IEmailService, BrevoEmailService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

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
