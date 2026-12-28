using System.Globalization;
using System.Text;

namespace PixCode;

/// <summary>
/// A static Pix charge. <see cref="ToString"/> returns the "copia e cola" text, which is also
/// the content of the QR Code (EMV MPM format, with the rules from Banco Central do Brasil).
/// </summary>
public sealed record PixPayload
{
    private const string Gui = "br.gov.bcb.pix";

    public required string Key { get; init; }
    public required string MerchantName { get; init; }
    public required string MerchantCity { get; init; }
    /// <summary>Null lets the payer type the amount.</summary>
    public decimal? Amount { get; init; }
    /// <summary>Up to 25 letters and digits. "***" means no identifier.</summary>
    public string TxId { get; init; } = "***";
    public string? Description { get; init; }

    public override string ToString()
    {
        if (Amount is { } value && (value <= 0 || decimal.Round(value, 2) != value))
            throw new ArgumentException("amount must be positive, with up to 2 decimal places");
        if (TxId != "***" && (TxId.Length is 0 or > 25 || !TxId.All(char.IsAsciiLetterOrDigit)))
            throw new ArgumentException("txid must have 1 to 25 letters or digits");

        var key = PixKey.Normalize(Key);
        var account = Field("00", Gui) + Field("01", key);
        if (!string.IsNullOrWhiteSpace(Description))
        {
            // Name, key and description share one 99-character field.
            var room = 99 - account.Length - 4;
            var text = Plain(Description);
            if (room > 0) account += Field("02", text.Length > room ? text[..room] : text);
        }

        var body = new StringBuilder()
            .Append(Field("00", "01"))
            .Append(Field("26", account))
            .Append(Field("52", "0000"))
            .Append(Field("53", "986")); // BRL
        if (Amount is { } amount) body.Append(Field("54", amount.ToString("0.00", CultureInfo.InvariantCulture)));
        body.Append(Field("58", "BR"))
            .Append(Field("59", Required(MerchantName, 25, "merchant name")))
            .Append(Field("60", Required(MerchantCity, 15, "merchant city")))
            .Append(Field("62", Field("05", TxId)))
            .Append("6304");
        return body + Crc16.Compute(body.ToString());
    }

    /// <summary>Reads a static "copia e cola" text and checks it. Throws FormatException when it is damaged.</summary>
    public static PixPayload Parse(string text)
    {
        text = text.Trim();
        if (text.Length < 8 || text[^8..^4] != "6304") throw new FormatException("the CRC field is missing");
        if (!Crc16.Compute(text[..^4]).Equals(text[^4..], StringComparison.OrdinalIgnoreCase))
            throw new FormatException("the CRC does not match: the text was cut or changed");

        var fields = Read(text);
        var account = Read(Get(fields, "26"));
        if (!Get(account, "00").Equals(Gui, StringComparison.OrdinalIgnoreCase))
            throw new FormatException("this is not a Pix code");
        if (account.ContainsKey("25"))
            throw new FormatException("dynamic Pix codes are not supported");

        return new PixPayload
        {
            Key = Get(account, "01"),
            Description = account.GetValueOrDefault("02"),
            Amount = !fields.TryGetValue("54", out var amount) ? null
                : decimal.TryParse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ? value
                : throw new FormatException("invalid amount"),
            MerchantName = Get(fields, "59"),
            MerchantCity = Get(fields, "60"),
            TxId = fields.TryGetValue("62", out var extra) && Read(extra).TryGetValue("05", out var id) ? id : "***",
        };
    }

    private static string Field(string id, string value) =>
        value.Length > 99 ? throw new ArgumentException($"field {id} is too long") : $"{id}{value.Length:00}{value}";

    private static string Get(Dictionary<string, string> fields, string id) =>
        fields.TryGetValue(id, out var value) ? value : throw new FormatException($"field {id} is missing");

    private static Dictionary<string, string> Read(string text)
    {
        var fields = new Dictionary<string, string>();
        for (var i = 0; i < text.Length;)
        {
            if (i + 4 > text.Length
                || !int.TryParse(text.AsSpan(i + 2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var size)
                || i + 4 + size > text.Length)
                throw new FormatException($"broken field at position {i}");
            fields[text.Substring(i, 2)] = text.Substring(i + 4, size);
            i += 4 + size;
        }
        return fields;
    }

    private static string Required(string value, int max, string name)
    {
        var text = Plain(value);
        if (text.Length == 0) throw new ArgumentException($"{name} is required");
        return text.Length > max ? text[..max].TrimEnd() : text;
    }

    /// <summary>Removes accents and symbols that some banking apps refuse.</summary>
    private static string Plain(string value) => new string(value.Normalize(NormalizationForm.FormD)
        .Where(c => c is >= ' ' and <= '~').ToArray()).Trim();
}
