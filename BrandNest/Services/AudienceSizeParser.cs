using System;
using System.Globalization;

namespace BrandNest.Services;

/// <summary>
/// Pure, static, side-effect-free parser for human-written audience size strings
/// such as "50k-100k", "10k+", "1.2M", "500", "1,000", "100K".
/// Never throws: any unparseable or empty input returns 0 (minimum) or int.MaxValue (maximum).
/// Kept separate from the service so it can be unit-tested directly.
/// </summary>
public static class AudienceSizeParser
{
    /// <summary>
    /// Parses the MINIMUM audience from a string like "50k-100k" or "10k+".
    /// Examples: "50k-100k" -> 50000, "10k+" -> 10000, "1.2M" -> 1200000,
    /// "500" -> 500, "1,000" -> 1000, "100K" -> 100000.
    /// Empty/null/garbage -> 0 (caller treats 0 as "unknown", which scores 0 audience points).
    /// </summary>
    public static int ParseMin(string? audienceSize)
    {
        if (string.IsNullOrWhiteSpace(audienceSize))
            return 0;

        // Take the first token before a range separator ('-') or a '+' marker.
        var firstToken = SplitFirst(audienceSize);
        return ParseToken(firstToken, fallback: 0);
    }

    /// <summary>
    /// Parses the MAXIMUM audience from a string like "50k-100k".
    /// Examples: "50k-100k" -> 100000, "10k+" -> int.MaxValue (open ended),
    /// "500" -> 500, "1,000" -> 1000.
    /// Empty/null/garbage -> int.MaxValue (treated as "no upper bound").
    /// </summary>
    public static int ParseMax(string? audienceSize)
    {
        if (string.IsNullOrWhiteSpace(audienceSize))
            return int.MaxValue;

        // "10k+" means open-ended: no upper bound.
        if (audienceSize.Trim().EndsWith("+", StringComparison.Ordinal))
            return int.MaxValue;

        var parts = audienceSize.Split('-');
        if (parts.Length < 2)
        {
            // Single value: min == max, unless it is unparseable (0), in which
            // case treat it as "no upper bound" so a garbage value never claims
            // a zero audience and never wrongly excludes the row from a max filter.
            var single = ParseMin(audienceSize);
            return single > 0 ? single : int.MaxValue;
        }

        return ParseToken(parts[1], fallback: int.MaxValue);
    }

    /// <summary>
    /// Returns the first token of a range string, e.g. "50k-100k" -> "50k", "10k+" -> "10k".
    /// </summary>
    private static string SplitFirst(string input)
    {
        var trimmed = input.Trim();
        var plusIndex = trimmed.IndexOf('+');
        var dashIndex = trimmed.IndexOf('-');

        int cut = -1;
        if (plusIndex >= 0) cut = plusIndex;
        if (dashIndex >= 0 && (cut < 0 || dashIndex < cut)) cut = dashIndex;

        return cut >= 0 ? trimmed.Substring(0, cut) : trimmed;
    }

    /// <summary>
    /// Parses a single token such as "50k", "1.2m", "1,000", "500".
    /// Returns <paramref name="fallback"/> if the token cannot be parsed.
    /// </summary>
    private static int ParseToken(string? token, int fallback)
    {
        if (string.IsNullOrWhiteSpace(token))
            return fallback;

        var s = token.Trim().ToLowerInvariant().Replace(",", string.Empty);

        try
        {
            if (s.EndsWith("k"))
            {
                var num = s.TrimEnd('k');
                if (double.TryParse(num, NumberStyles.Any, CultureInfo.InvariantCulture, out var k))
                    return (int)(k * 1000);
                return fallback;
            }

            if (s.EndsWith("m"))
            {
                var num = s.TrimEnd('m');
                if (double.TryParse(num, NumberStyles.Any, CultureInfo.InvariantCulture, out var m))
                    return (int)(m * 1_000_000);
                return fallback;
            }

            if (int.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
                return val;

            return fallback;
        }
        catch
        {
            // Overflow or any unexpected input: never throw.
            return fallback;
        }
    }
}