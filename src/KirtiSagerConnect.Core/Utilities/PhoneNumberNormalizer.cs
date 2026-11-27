using System.Text.RegularExpressions;

namespace KirtiSagerConnect.Core.Utilities;

public static partial class PhoneNumberNormalizer
{
    [GeneratedRegex(@"^\+[1-9]\d{6,14}$")]
    private static partial Regex E164Regex();

    /// <summary>
    /// Normalizes a mobile number to E.164 format (defaulting to +91 for 10-digit Indian numbers).
    /// Returns null if the input cannot be parsed as a valid mobile number.
    /// </summary>
    public static string? NormalizeToE164(string? rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
            return null;

        var trimmed = rawInput.Trim();
        var hasPlus = trimmed.StartsWith('+');
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());

        if (string.IsNullOrEmpty(digits))
            return null;

        string candidate;
        if (hasPlus)
        {
            candidate = "+" + digits;
        }
        else if (digits.Length == 10 && digits[0] is >= '6' and <= '9')
        {
            // Standard 10-digit Indian mobile number
            candidate = "+91" + digits;
        }
        else if (digits.Length == 11 && digits.StartsWith('0') && digits[1] is >= '6' and <= '9')
        {
            // 0-prefixed 10-digit Indian mobile number
            candidate = "+91" + digits[1..];
        }
        else if (digits.Length == 12 && digits.StartsWith("91") && digits[2] is >= '6' and <= '9')
        {
            candidate = "+" + digits;
        }
        else
        {
            return null;
        }

        return E164Regex().IsMatch(candidate) ? candidate : null;
    }
}
