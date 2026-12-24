using System.Globalization;

namespace Osrs.Web.Components.Shared;

/// <summary>Number formatting shared by all pages.</summary>
public static class Fmt
{
    public static string Gp(long value) => Math.Abs(value) switch
    {
        >= 1_000_000_000 => $"{value / 1e9:0.##}B",
        >= 100_000_000 => $"{value / 1e6:0}M",
        >= 1_000_000 => $"{value / 1e6:0.#}M",
        >= 10_000 => $"{value / 1e3:0}K",
        _ => $"{value:N0}"
    };

    /// <summary>Reads amounts the way players write them: 72m, 1.2b, 350k or 1,000,000. Null when it can't be read.</summary>
    public static long? ParseGp(string text)
    {
        text = text.Trim().ToLowerInvariant().Replace(" ", "");
        var factor = text.LastOrDefault() switch { 'k' => 1e3, 'm' => 1e6, 'b' => 1e9, _ => 1 };
        if (factor > 1)
        {
            text = text[..^1];
            // "1,200m" is 1.2 billion, but "1,25b" uses the comma as a decimal point. Thousands of billions don't exist.
            text = factor < 1e9 && System.Text.RegularExpressions.Regex.IsMatch(text, @"^\d{1,3}(,\d{3})+(\.\d+)?$")
                ? text.Replace(",", "") : text.Replace(',', '.');
        }
        else
            text = text.Replace(",", "").Replace(".", "");

        return double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
            && amount * factor <= 1e15
            ? (long)Math.Round(amount * factor)
            : null;
    }

    /// <summary>A share as a percentage that never rounds to an impossible 0% or 100%.</summary>
    public static string Percent(double share) => share switch
    {
        <= 0 => "0%",
        < 0.001 => "<0.1%",
        < 0.1 => $"{share * 100:0.0}%",
        >= 1 => "100%",
        > 0.999 => ">99.9%",
        > 0.99 => $"{share * 100:0.0}%",
        _ => $"{share * 100:0}%"
    };

    public static string OneIn(double chance) => chance <= 0 ? "never" : $"1/{1 / chance:#,0.#}";

    public static string Date(DateOnly? date) => date?.ToString("d MMM yyyy") ?? "";

    public static string Ago(DateTimeOffset? time, DateTimeOffset now) => (now - time) switch
    {
        null => "never",
        { TotalMinutes: < 1 } => "just now",
        { TotalHours: < 1 } t => $"{t.TotalMinutes:0} min ago",
        { TotalDays: < 1 } t => $"{Math.Floor(t.TotalHours):0} h ago",
        { } t => $"{Math.Floor(t.TotalDays):0} d ago"
    };
}
