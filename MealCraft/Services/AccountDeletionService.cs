using MealCraft.Data;
using MealCraft.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MealCraft.Services;

public sealed class AccountDeletionService
{
    private readonly MealCraftDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AccountDeletionService> _logger;

    public AccountDeletionService(
        MealCraftDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ILogger<AccountDeletionService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<IdentityResult> DeleteAccountAsync(
        ClaimsPrincipal principal,
        string currentPassword,
        bool confirmDeletion)
    {
        // Verify that the user is authenticated.
        if (principal.Identity?.IsAuthenticated != true)
        {
            return Failure("You must be logged in to delete your account.");
        }

        // Retrieve the currently authenticated user.
        var user = await _userManager.GetUserAsync(principal);

        if (user is null)
        {
            return Failure("Account information could not be loaded.");
        }

        // Protect the designated Demo User account.
        if (string.Equals(
            user.Email,
            DbSeeder.DemoEmail,
            StringComparison.OrdinalIgnoreCase))
        {
            return Failure("The Demo User account cannot be deleted.");
        }

        // Require explicit confirmation.
        if (!confirmDeletion)
        {
            return Failure("You must confirm permanent account deletion.");
        }

        // Verify the user's current password.
        if (string.IsNullOrWhiteSpace(currentPassword) ||
            !await _userManager.CheckPasswordAsync(user, currentPassword))
        {
            return Failure("Your current password is incorrect.");
        }

        var userId = user.Id;

        // Begin a database transaction.
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync();

        try
        {
            // Verify that no records belonging to other users
            // reference data owned by this account.

            var hasExternalReferences =

                await _dbContext.RecipeIngredients.AnyAsync(item =>
                    item.Recipe.UserId != userId &&
                    item.Product != null &&
                    item.Product.UserId == userId)

                || await _dbContext.PlannedMeals.AnyAsync(item =>
                    item.MealPlan.UserId != userId &&
                    item.Recipe.UserId == userId)

                || await _dbContext.GroceryListItems.AnyAsync(item =>
                    (item.OwnerUserId == userId &&
                     item.MealPlan.UserId != userId) ||

                    (item.OwnerUserId != userId &&
                     item.MealPlan.UserId == userId) ||

                    (item.OwnerUserId != userId &&
                     item.Product != null &&
                     item.Product.UserId == userId))

                || await _dbContext.GroceryItemSources.AnyAsync(item =>
                    item.GroceryListItem.OwnerUserId != userId &&
                    (
                        (item.PlannedMeal != null &&
                         item.PlannedMeal.MealPlan.UserId == userId)

                        ||

                        (item.RecipeIngredient != null &&
                         item.RecipeIngredient.Recipe.UserId == userId)
                    ));

            if (hasExternalReferences)
            {
                await transaction.RollbackAsync();

                return Failure(
                    "Your account could not be deleted because " +
                    "conflicting data relationships were detected.");
            }

            // 1. Delete grocery item sources.
            await _dbContext.GroceryItemSources
                .Where(item =>
                    item.GroceryListItem.OwnerUserId == userId)
                .ExecuteDeleteAsync();

            // 2. Delete generated grocery list items.
            await _dbContext.GroceryListItems
                .Where(item => item.OwnerUserId == userId)
                .ExecuteDeleteAsync();

            // 3. Delete standalone grocery list items.
            await _dbContext.StandaloneGroceryItems
                .Where(item => item.OwnerUserId == userId)
                .ExecuteDeleteAsync();

            // 4. Delete planned meals.
            await _dbContext.PlannedMeals
                .Where(item => item.MealPlan.UserId == userId)
                .ExecuteDeleteAsync();

            // 5. Delete meal plans.
            await _dbContext.MealPlans
                .Where(item => item.UserId == userId)
                .ExecuteDeleteAsync();

            // 6. Delete recipe tags.
            await _dbContext.RecipeTags
                .Where(item => item.Recipe.UserId == userId)
                .ExecuteDeleteAsync();

            // 7. Delete recipe ingredients.
            await _dbContext.RecipeIngredients
                .Where(item => item.Recipe.UserId == userId)
                .ExecuteDeleteAsync();

            // 8. Delete recipes.
            await _dbContext.Recipes
                .Where(item => item.UserId == userId)
                .ExecuteDeleteAsync();

            // 9. Delete products.
            await _dbContext.Products
                .Where(item => item.UserId == userId)
                .ExecuteDeleteAsync();

            // 10. Delete the ASP.NET Core Identity user account.
            var result = await _userManager.DeleteAsync(user);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();

                _dbContext.ChangeTracker.Clear();

                return result;
            }

            // Commit all deletion operations.
            await transaction.CommitAsync();

            return IdentityResult.Success;
        }
        catch (Exception ex)
        {
            // Reverse all deletion operations if anything fails.
            await transaction.RollbackAsync();

            _dbContext.ChangeTracker.Clear();

            _logger.LogError(
                ex,
                "Account deletion failed.");

            return Failure(
                "Your account could not be deleted. " +
                "Please try again.");
        }
    }

    private static IdentityResult Failure(string message)
    {
        return IdentityResult.Failed(
            new IdentityError
            {
                Code = "AccountDeletionFailed",
                Description = message
            });
    }
}