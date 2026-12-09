using MealCraft.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;

namespace MealCraft.Services;

public sealed class UserSessionService(
    IServiceScopeFactory scopeFactory,
    AuthenticationStateProvider authenticationStateProvider)
{
    public async Task<bool> IsValidAsync(string? expectedUserId)
    {
        if (string.IsNullOrWhiteSpace(expectedUserId))
        {
            return false;
        }

        var authenticationState =
            await authenticationStateProvider
                .GetAuthenticationStateAsync();

        var principal = authenticationState.User;

        if (principal.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        // Use a fresh database context for each validation.
        await using var scope =
            scopeFactory.CreateAsyncScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var signInManager = scope.ServiceProvider
            .GetRequiredService<SignInManager<ApplicationUser>>();

        // Ensure the operation belongs to the authenticated user.
        if (userManager.GetUserId(principal) != expectedUserId)
        {
            return false;
        }

        // Verify that the account still exists and its
        // security stamp is still valid.
        var user = await signInManager
            .ValidateSecurityStampAsync(principal);

        return user is not null;
    }
}