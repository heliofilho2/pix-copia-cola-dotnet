using System.Text.RegularExpressions;

namespace PixCode;

/// <summary>Accepts keys the way people type them and returns them the way Pix wants.</summary>
public static partial class PixKey
{
    public static string Normalize(string key)
    {
        key = key.Trim();
        if (key.Contains('@'))
            return Email().IsMatch(key) && key.Length <= 77 ? key.ToLowerInvariant() : throw Invalid();
        if (Guid.TryParseExact(key, "D", out var random)) return random.ToString();

        var digits = new string(key.Where(char.IsAsciiDigit).ToArray());
        if (key.StartsWith('+')) return digits.Length is >= 10 and <= 15 ? "+" + digits : throw Invalid();
        if (key.Any(char.IsAsciiLetter)) throw Invalid();
        if (digits.Length == 14 && IsCnpj(digits)) return digits;
        if (digits.Length == 11 && IsCpf(digits)) return digits;

        // 11 digits can be a CPF or a mobile number. It is a phone only when the CPF digits do not match.
        if (digits.Length == 11 && digits[2] == '9') return "+55" + digits;
        throw Invalid();
    }

    private static ArgumentException Invalid() =>
        new("invalid Pix key: use CPF, CNPJ, e-mail, phone or random key");

    private static bool IsCpf(string d) => d.Distinct().Count() > 1
        && Digit(d[..9], [10, 9, 8, 7, 6, 5, 4, 3, 2]) == d[9]
        && Digit(d[..10], [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]) == d[10];

    private static bool IsCnpj(string d) => d.Distinct().Count() > 1
        && Digit(d[..12], [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == d[12]
        && Digit(d[..13], [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) == d[13];

    private static char Digit(string digits, int[] weights)
    {
        var rest = digits.Zip(weights, (d, w) => (d - '0') * w).Sum() % 11;
        return (char)('0' + (rest < 2 ? 0 : 11 - rest));
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Email();
}
