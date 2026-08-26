using System.Text;
using System.Text.RegularExpressions;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class BarcodeService : IBarcodeService
{
    private static readonly Regex DigitsOnly = new(@"^\d+$", RegexOptions.Compiled);

    public BarcodeSymbology Detect(string raw)
    {
        var normalized = NormalizeInternal(raw);
        if (string.IsNullOrEmpty(normalized))
            return BarcodeSymbology.Unknown;

        if (normalized.Length == 13 && DigitsOnly.IsMatch(normalized) && IsValidEan13(normalized))
            return BarcodeSymbology.Ean13;

        if (IsValidCode128(normalized))
            return BarcodeSymbology.Code128;

        return BarcodeSymbology.Unknown;
    }

    public Result<string> Normalize(string raw)
    {
        var value = NormalizeInternal(raw);
        if (string.IsNullOrEmpty(value))
            return Result.Failure<string>(ErrorKeys.BarcodeEmpty);

        var kind = Detect(value);
        if (kind == BarcodeSymbology.Unknown)
            return Result.Failure<string>(ErrorKeys.InvalidBarcode);

        return Result.Success(value);
    }

    public bool IsValidEan13(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        value = value.Trim();
        if (value.Length != 13 || !DigitsOnly.IsMatch(value))
            return false;

        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var digit = value[i] - '0';
            sum += (i % 2 == 0) ? digit : digit * 3;
        }

        var check = (10 - (sum % 10)) % 10;
        return check == value[12] - '0';
    }

    public bool IsValidCode128(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        value = value.Trim();
        if (value.Length is < 1 or > 48)
            return false;

        foreach (var c in value)
        {
            if (c < 32 || c > 126)
                return false;
        }

        return true;
    }

    private static string NormalizeInternal(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var sb = new StringBuilder(raw.Length);
        foreach (var c in raw.Trim())
        {
            if (!char.IsControl(c) && !char.IsWhiteSpace(c))
                sb.Append(c);
        }

        return sb.ToString();
    }
}
