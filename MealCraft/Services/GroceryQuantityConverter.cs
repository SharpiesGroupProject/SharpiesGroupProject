using System.Globalization;

namespace MealCraft.Services;

public static class GroceryQuantityConverter
{
    private const decimal MilligramsToGrams = 0.001m;
    private const decimal KilogramsToGrams = 1000m;
    private const decimal OuncesToGrams = 28.349523125m;
    private const decimal PoundsToGrams = 453.59237m;
    private const decimal TeaspoonsToMilliliters = 5m;
    private const decimal TablespoonsToMilliliters = 15m;
    private const decimal CupsToMilliliters = 240m;
    private const decimal FluidOuncesToMilliliters = 29.5735295625m;
    private const decimal LitersToMilliliters = 1000m;

    public static bool TryConvertToGrams(decimal quantity, string unit, out decimal grams)
    {
        if (TryConvertMassToGrams(quantity, unit, out grams))
        {
            return true;
        }

        if (TryGetVolumeFactor(unit, out var milliliters))
        {
            grams = quantity * milliliters;
            return true;
        }

        grams = 0;
        return false;
    }

    public static bool TryConvertMassToGrams(decimal quantity, string unit, out decimal grams)
    {
        if (TryGetMassFactor(unit, out var factor))
        {
            grams = quantity * factor;
            return true;
        }

        grams = 0;
        return false;
    }

    public static string GetAggregationUnit(string unit) =>
        IsSupportedUnit(unit) ? "g" : unit.Trim().ToUpperInvariant();

    public static string FormatRecipeQuantity(decimal quantity, string unit) =>
        TryConvertToGrams(quantity, unit, out var grams)
            ? FormatGrams(grams)
            : FormatQuantity(quantity, unit);

    public static string FormatManualQuantity(string quantity)
    {
        if (TryParseQuantity(quantity, out var amount, out var unit)
            && TryConvertMassToGrams(amount, unit, out var grams))
        {
            return FormatGrams(grams);
        }

        return quantity;
    }

    private static string FormatGrams(decimal grams)
    {
        var amount = grams >= KilogramsToGrams ? grams / KilogramsToGrams : grams;
        var unit = grams >= KilogramsToGrams ? "kg" : "g";
        return $"{FormatNumber(amount)} {unit}";
    }

    private static string FormatQuantity(decimal quantity, string unit)
    {
        var amount = FormatNumber(quantity);
        return string.IsNullOrWhiteSpace(unit) ? amount : $"{amount} {unit}";
    }

    private static string FormatNumber(decimal amount) =>
        amount.ToString("0.############################", CultureInfo.InvariantCulture);

    private static bool IsSupportedUnit(string unit) =>
        TryGetMassFactor(unit, out _) || TryGetVolumeFactor(unit, out _);

    private static bool TryGetMassFactor(string unit, out decimal factor)
    {
        switch (NormalizeUnit(unit))
        {
            case "mg":
            case "milligram":
            case "milligrams":
                factor = MilligramsToGrams;
                return true;
            case "g":
            case "gram":
            case "grams":
                factor = 1m;
                return true;
            case "kg":
            case "kilogram":
            case "kilograms":
                factor = KilogramsToGrams;
                return true;
            case "oz":
            case "ounce":
            case "ounces":
                factor = OuncesToGrams;
                return true;
            case "lb":
            case "lbs":
            case "pound":
            case "pounds":
                factor = PoundsToGrams;
                return true;
            default:
                factor = 0;
                return false;
        }
    }

    private static bool TryGetVolumeFactor(string unit, out decimal factor)
    {
        switch (NormalizeUnit(unit))
        {
            case "tsp":
            case "teaspoon":
            case "teaspoons":
                factor = TeaspoonsToMilliliters;
                return true;
            case "tbsp":
            case "tablespoon":
            case "tablespoons":
                factor = TablespoonsToMilliliters;
                return true;
            case "cup":
            case "cups":
                factor = CupsToMilliliters;
                return true;
            case "floz":
            case "fluidounce":
            case "fluidounces":
                factor = FluidOuncesToMilliliters;
                return true;
            case "ml":
            case "milliliter":
            case "milliliters":
            case "millilitre":
            case "millilitres":
                factor = 1m;
                return true;
            case "l":
            case "liter":
            case "liters":
            case "litre":
            case "litres":
                factor = LitersToMilliliters;
                return true;
            default:
                factor = 0;
                return false;
        }
    }

    private static string NormalizeUnit(string unit) =>
        string.Concat(unit.Trim().ToLowerInvariant().Where(character =>
            !char.IsWhiteSpace(character) && character != '.'));

    private static bool TryParseQuantity(string value, out decimal quantity, out string unit)
    {
        var trimmed = value.Trim();
        var numberLength = 0;
        var decimalPointSeen = false;
        var digitSeen = false;

        for (var index = 0; index < trimmed.Length; index++)
        {
            var character = trimmed[index];
            if (char.IsDigit(character))
            {
                digitSeen = true;
                numberLength++;
            }
            else if (character == '.' && !decimalPointSeen)
            {
                decimalPointSeen = true;
                numberLength++;
            }
            else if ((character == '+' || character == '-') && index == 0)
            {
                numberLength++;
            }
            else
            {
                break;
            }
        }

        if (!digitSeen
            || !decimal.TryParse(
                trimmed.AsSpan(0, numberLength),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out quantity))
        {
            quantity = 0;
            unit = "";
            return false;
        }

        unit = trimmed[numberLength..].Trim();
        return unit.Length > 0;
    }
}
