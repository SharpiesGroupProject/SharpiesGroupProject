using MealCraft.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace MealCraft.Services;

public sealed class IdentityRevalidatingAuthenticationStateProvider
    : RevalidatingServerAuthenticationStateProvider
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IdentityOptions _identityOptions;

    public IdentityRevalidatingAuthenticationStateProvider(
        ILoggerFactory loggerFactory,
        IServiceScopeFactory scopeFactory,
        IOptions<IdentityOptions> identityOptions)
        : base(loggerFactory)
    {
        _scopeFactory = scopeFactory;
        _identityOptions = identityOptions.Value;
    }

    // Periodically verify that the authenticated user
    // still exists and has a valid security stamp.
    protected override TimeSpan RevalidationInterval =>
        TimeSpan.FromSeconds(10);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState,
        CancellationToken cancellationToken)
    {
        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var principal = authenticationState.User;

        var user = await userManager.GetUserAsync(principal);

        // The user's account may have been deleted
        // in another browser session.
        if (user is null)
        {
            return false;
        }

        if (!userManager.SupportsUserSecurityStamp)
        {
            return true;
        }

        var principalStamp = principal.FindFirst(
            _identityOptions.ClaimsIdentity.SecurityStampClaimType)
            ?.Value;

        var userStamp =
            await userManager.GetSecurityStampAsync(user);

        return principalStamp == userStamp;
    }
}