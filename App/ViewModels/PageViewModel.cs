using System.ComponentModel.DataAnnotations;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace StockDesk.ViewModels;

public abstract class PageViewModel : ObservableValidator
{
    public abstract string Title { get; }
    public abstract string Glyph { get; }

    /// <summary>Called each time the page is opened, so it always shows current data.</summary>
    public abstract Task LoadAsync();
}

/// <summary>
/// Number fields are bound as text. That way "abc" stays visible with an error,
/// and can't be silently ignored while an older value gets saved.
/// </summary>
public static class NumberInput
{
    public static bool TryDecimal(string? text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Float & ~NumberStyles.AllowExponent, CultureInfo.CurrentCulture, out value);

    public static bool TryWhole(string? text, out int value) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value);

    public static decimal ToDecimal(string text) => TryDecimal(text, out var value) ? value : 0;
    public static int ToWhole(string text) => TryWhole(text, out var value) ? value : 0;
}

public class DecimalTextAttribute(double max) : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        NumberInput.TryDecimal(value as string, out var number)
        && number >= 0 && number <= (decimal)max && decimal.Round(number, 2) == number;
}

public class WholeTextAttribute(int min) : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        NumberInput.TryWhole(value as string, out var number) && number >= min && number <= 1_000_000;
}
