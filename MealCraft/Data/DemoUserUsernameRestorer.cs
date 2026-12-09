using MealCraft.Models;
using Microsoft.AspNetCore.Identity;

namespace MealCraft.Data;

public static class DemoUserUsernameRestorer
{
    public static async Task<bool> RestoreAsync(
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment)
    {
        // Only allow username restoration in Development.
        if (!environment.IsDevelopment())
        {
            Console.WriteLine(
                "Demo User username restoration is only allowed in Development.");

            return false;
        }

        // Locate the designated Demo User account.
        var demoUser = await userManager.FindByEmailAsync(
            DbSeeder.DemoEmail);

        if (demoUser is null)
        {
            Console.WriteLine(
                "The Demo User account was not found.");

            return false;
        }

        // Check whether the original username is already assigned.
        if (string.Equals(
            demoUser.UserName,
            DbSeeder.DemoName,
            StringComparison.Ordinal))
        {
            Console.WriteLine(
                "The Demo User is already using its original username.");

            return true;
        }

        // Check whether another account owns the original username.
        var existingUser = await userManager.FindByNameAsync(
            DbSeeder.DemoName);

        if (existingUser is not null &&
            existingUser.Id != demoUser.Id)
        {
            Console.WriteLine(
                "The original Demo User username is assigned to another account.");

            Console.WriteLine(
                "The Demo User username could not be restored.");

            return false;
        }

        // Restore the original username.
        var result = await userManager.SetUserNameAsync(
            demoUser,
            DbSeeder.DemoName);

        if (result.Succeeded)
        {
            Console.WriteLine(
                "The Demo User username was successfully restored.");

            return true;
        }

        Console.WriteLine(
            "The Demo User username could not be restored.");

        foreach (var error in result.Errors)
        {
            Console.WriteLine($"- {error.Code}");
        }

        return false;
    }
}