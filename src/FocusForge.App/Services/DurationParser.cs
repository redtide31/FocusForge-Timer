#nullable enable

using System.Text.RegularExpressions;

namespace FocusForge.App.Services;

/// <summary>
/// Deterministic parser for natural-language duration strings.
/// Uses regex only -- no NLP. Returns null for unparseable input.
/// </summary>
public static class DurationParser
{
    // "1:30:00" → h:m:s   or   "5:00" → m:s
    private static readonly Regex ColonPattern =
        new(@"^\s*(\d+):(\d{1,2}):(\d{1,2})\s*$", RegexOptions.Compiled);

    private static readonly Regex ColonShortPattern =
        new(@"^\s*(\d+):(\d{1,2})\s*$", RegexOptions.Compiled);

    // Individual unit tokens: "1h", "30m", "45s", "1 hour", "30 minutes", etc.
    private static readonly Regex TokenPattern =
        new(
            @"(\d+(?:\.\d+)?)\s*" +
            @"(hours?|hrs?|h|minutes?|mins?|m|seconds?|secs?|s)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Bare integer (no unit) → treat as seconds
    private static readonly Regex BareNumberPattern =
        new(@"^\s*(\d+)\s*$", RegexOptions.Compiled);

    /// <summary>
    /// Parse a human-friendly duration string into a <see cref="TimeSpan"/>.
    /// Returns null when the input cannot be understood.
    /// </summary>
    public static TimeSpan? Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        input = input.Trim();

        // Try colon formats first
        var match = ColonPattern.Match(input);
        if (match.Success)
        {
            if (int.TryParse(match.Groups[1].Value, out int h) &&
                int.TryParse(match.Groups[2].Value, out int m) &&
                int.TryParse(match.Groups[3].Value, out int s))
            {
                return new TimeSpan(h, m, s);
            }
        }

        match = ColonShortPattern.Match(input);
        if (match.Success)
        {
            if (int.TryParse(match.Groups[1].Value, out int m) &&
                int.TryParse(match.Groups[2].Value, out int s))
            {
                return new TimeSpan(0, m, s);
            }
        }

        // Try unit-bearing tokens: "1h 30m 15s", "20 min", etc.
        var matches = TokenPattern.Matches(input);
        if (matches.Count > 0)
        {
            double totalSeconds = 0;
            foreach (Match tok in matches)
            {
                if (!double.TryParse(tok.Groups[1].Value, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out double value))
                    continue;

                string unit = tok.Groups[2].Value.ToLowerInvariant();

                if (unit.StartsWith("h"))
                    totalSeconds += value * 3600;
                else if (unit.StartsWith("m"))
                    totalSeconds += value * 60;
                else // seconds
                    totalSeconds += value;
            }

            if (totalSeconds > 0)
                return TimeSpan.FromSeconds(totalSeconds);
        }

        // Bare number → seconds
        match = BareNumberPattern.Match(input);
        if (match.Success && int.TryParse(match.Groups[1].Value, out int bare))
        {
            return TimeSpan.FromSeconds(bare);
        }

        return null;
    }
}
