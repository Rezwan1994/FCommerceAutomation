using System.Text.RegularExpressions;

namespace BizPilotAI.Application.Common;

public static partial class BangladeshPhoneNormalizer
{
    [GeneratedRegex(@"[^\d+]")]
    private static partial Regex NonDigitRegex();

    /// <summary>
    /// Normalizes Bangladeshi mobile numbers into E.164 format (+8801XXXXXXXXX).
    /// </summary>
    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var cleaned = NonDigitRegex().Replace(raw.Trim(), "");
        if (cleaned.StartsWith("+880") && cleaned.Length == 14) return cleaned;
        if (cleaned.StartsWith("880") && cleaned.Length == 13) return "+" + cleaned;
        if (cleaned.StartsWith("01") && cleaned.Length == 11) return "+88" + cleaned;
        if (cleaned.StartsWith("1") && cleaned.Length == 10) return "+880" + cleaned;
        return cleaned;
    }
}
