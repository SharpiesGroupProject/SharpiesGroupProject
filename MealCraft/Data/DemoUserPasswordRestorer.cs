using MealCraft.Models;
using Microsoft.AspNetCore.Identity;

namespace MealCraft.Data;

public static class DemoUserPasswordRestorer
{
    private const string DemoUserEmail = "demo@mealcraft.local";

    public static async Task<bool> RestoreAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        // Only allow password restoration in Development.
        if (!environment.IsDevelopment())
        {
            Console.WriteLine(
                "Demo User password restoration is only allowed in Development.");

            return false;
        }

        // Retrieve the original Demo User password.
        var originalPassword = configuration["DemoUser:Password"];

        if (string.IsNullOrWhiteSpace(originalPassword))
        {
            Console.WriteLine(
                "The Demo User password is not configured in User Secrets.");

            return false;
        }

        // Locate the Demo User account.
        var demoUser = await userManager.FindByEmailAsync(DemoUserEmail);

        if (demoUser is null)
        {
            Console.WriteLine("The Demo User account was not found.");

            return false;
        }

        // Check whether the original password already works.
        if (await userManager.CheckPasswordAsync(demoUser, originalPassword))
        {
            Console.WriteLine(
                "The Demo User is already using its original password.");

            return true;
        }

        // Generate a password reset token.
        var resetToken =
            await userManager.GeneratePasswordResetTokenAsync(demoUser);

        // Restore the original password.
        var result = await userManager.ResetPasswordAsync(
            demoUser,
            resetToken,
            originalPassword);

        if (result.Succeeded)
        {
            Console.WriteLine(
                "The Demo User password was successfully restored.");

            return true;
        }

        Console.WriteLine("The Demo User password could not be restored.");

        foreach (var error in result.Errors)
        {
            Console.WriteLine($"- {error.Code}");
        }

        return false;
    }
}