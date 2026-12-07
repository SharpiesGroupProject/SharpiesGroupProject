using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MealCraft.Migrations
{
    /// <inheritdoc />
    public partial class SetNullOnDeletedRecipeIngredientSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GroceryItemSources_RecipeIngredient_RecipeIngredientId",
                table: "GroceryItemSources");

            migrationBuilder.AddForeignKey(
                name: "FK_GroceryItemSources_RecipeIngredient_RecipeIngredientId",
                table: "GroceryItemSources",
                column: "RecipeIngredientId",
                principalTable: "RecipeIngredient",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GroceryItemSources_RecipeIngredient_RecipeIngredientId",
                table: "GroceryItemSources");

            migrationBuilder.AddForeignKey(
                name: "FK_GroceryItemSources_RecipeIngredient_RecipeIngredientId",
                table: "GroceryItemSources",
                column: "RecipeIngredientId",
                principalTable: "RecipeIngredient",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
