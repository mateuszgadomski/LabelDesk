using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using LabelDesk.Models;

namespace LabelDesk.Services;

public interface IDynamicFieldService
{
    string Evaluate(LabelField field, string? ruleSpec, DateTime? referenceDate = null, Random? random = null);
    DynamicRule ParseRule(string? ruleSpec);
    string FormatRule(DynamicRule rule);
    string GeneratePreview(DynamicRule rule, DateTime? referenceDate = null);
    string GetSummary(DynamicRule rule, ILocalizationService localization);
    IReadOnlyList<string> GetSupportedDateFormats();
}

public sealed partial class DynamicFieldService : IDynamicFieldService
{
    private static readonly string[] StandardDateFormats =
    [
        "dd.MM.yyyy",
        "dd-MM-yyyy",
        "yyyy-MM-dd",
        "dd/MM/yyyy",
        "d MMMM yyyy",
        "dd.MM.yy",
        "yyyyMMdd",
        "MM/dd/yyyy"
    ];

    public IReadOnlyList<string> GetSupportedDateFormats() => StandardDateFormats;

    public string Evaluate(LabelField field, string? ruleSpec, DateTime? referenceDate = null, Random? random = null)
    {
        var rule = ParseRule(ruleSpec);
        var rng = random ?? Random.Shared;
        var now = referenceDate ?? DateTime.Today;

        return rule.Kind switch
        {
            DynamicRuleKind.RandomText => EvaluateRandomText(rule, field, rng),
            DynamicRuleKind.CurrentDate => EvaluateCurrentDate(rule, now),
            DynamicRuleKind.OffsetDate => EvaluateOffsetDate(rule, now),
            DynamicRuleKind.RandomDateRange => EvaluateRandomDateRange(rule, now, rng),
            DynamicRuleKind.CustomPattern => EvaluateCustomPattern(rule, now, rng),
            _ => field.DefaultValue ?? string.Empty
        };
    }

    public string GeneratePreview(DynamicRule rule, DateTime? referenceDate = null)
    {
        var dummyField = new LabelField { Key = "preview", Role = LabelFieldRole.Dynamic };
        return Evaluate(dummyField, FormatRule(rule), referenceDate);
    }

    public DynamicRule ParseRule(string? ruleSpec)
    {
        if (string.IsNullOrWhiteSpace(ruleSpec))
            return new DynamicRule { Kind = DynamicRuleKind.RandomText };

        var trimmed = ruleSpec.Trim();

        // 1. JSON formatted rule
        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<DynamicRule>(trimmed, JsonOptions.Default);
                if (parsed != null)
                    return parsed;
            }
            catch
            {
                // Fallback to text parsing
            }
        }

        // 2. Compact prefix format: "random:a|b|c", "today:format", "offset:+30d:format"
        if (trimmed.StartsWith("random:", StringComparison.OrdinalIgnoreCase))
        {
            var raw = trimmed["random:".Length..];
            var items = raw.Split(['|', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
                           .Select(s => s.Trim())
                           .Where(s => !string.IsNullOrEmpty(s))
                           .ToList();
            return new DynamicRule { Kind = DynamicRuleKind.RandomText, Options = items };
        }

        if (trimmed.StartsWith("today:", StringComparison.OrdinalIgnoreCase))
        {
            var format = trimmed["today:".Length..].Trim();
            return new DynamicRule { Kind = DynamicRuleKind.CurrentDate, DateFormat = string.IsNullOrWhiteSpace(format) ? "dd.MM.yyyy" : format };
        }

        if (trimmed.StartsWith("offset:", StringComparison.OrdinalIgnoreCase))
        {
            return ParseCompactOffsetRule(trimmed["offset:".Length..].Trim());
        }

        if (trimmed.StartsWith("pattern:", StringComparison.OrdinalIgnoreCase))
        {
            return new DynamicRule { Kind = DynamicRuleKind.CustomPattern, Pattern = trimmed["pattern:".Length..].Trim() };
        }

        // 3. Plain multiline text is treated as RandomText options
        var lines = trimmed.Split(['\n', '\r', '|'], StringSplitOptions.RemoveEmptyEntries)
                           .Select(s => s.Trim())
                           .Where(s => !string.IsNullOrEmpty(s))
                           .ToList();

        if (lines.Count > 0)
        {
            return new DynamicRule { Kind = DynamicRuleKind.RandomText, Options = lines };
        }

        return new DynamicRule { Kind = DynamicRuleKind.RandomText };
    }

    public string FormatRule(DynamicRule rule)
    {
        return JsonSerializer.Serialize(rule, JsonOptions.Compact);
    }

    public string GetSummary(DynamicRule rule, ILocalizationService localization)
    {
        return rule.Kind switch
        {
            DynamicRuleKind.RandomText =>
                localization.Get("Field.Dynamic.SummaryRandom", rule.Options.Count),
            DynamicRuleKind.CurrentDate =>
                localization.Get("Field.Dynamic.SummaryCurrentDate", string.IsNullOrWhiteSpace(rule.DateFormat) ? "dd.MM.yyyy" : rule.DateFormat),
            DynamicRuleKind.OffsetDate =>
                localization.Get("Field.Dynamic.SummaryOffset", rule.OffsetAmount, FormatOffsetUnit(rule.OffsetUnit, localization), string.IsNullOrWhiteSpace(rule.DateFormat) ? "dd.MM.yyyy" : rule.DateFormat),
            DynamicRuleKind.RandomDateRange =>
                localization.Get("Field.Dynamic.SummaryRandomDate", rule.MinMonthOffset, rule.MaxMonthOffset),
            DynamicRuleKind.CustomPattern =>
                localization.Get("Field.Dynamic.SummaryPattern"),
            _ => localization.Get("Field.Dynamic.SummaryDefault")
        };
    }

    private static string FormatOffsetUnit(DateOffsetUnit unit, ILocalizationService loc) => unit switch
    {
        DateOffsetUnit.Days => loc.Get("Field.Dynamic.UnitDays"),
        DateOffsetUnit.Months => loc.Get("Field.Dynamic.UnitMonths"),
        DateOffsetUnit.Years => loc.Get("Field.Dynamic.UnitYears"),
        _ => "dni"
    };

    private static string EvaluateRandomText(DynamicRule rule, LabelField field, Random rng)
    {
        if (rule.Options.Count == 0)
            return field.DefaultValue ?? string.Empty;

        var index = rng.Next(rule.Options.Count);
        return rule.Options[index];
    }

    private static string EvaluateCurrentDate(DynamicRule rule, DateTime now)
    {
        var format = string.IsNullOrWhiteSpace(rule.DateFormat) ? "dd.MM.yyyy" : rule.DateFormat;
        return now.ToString(format, CultureInfo.CurrentCulture);
    }

    private static string EvaluateOffsetDate(DynamicRule rule, DateTime now)
    {
        var format = string.IsNullOrWhiteSpace(rule.DateFormat) ? "dd.MM.yyyy" : rule.DateFormat;
        var target = rule.OffsetUnit switch
        {
            DateOffsetUnit.Months => now.AddMonths(rule.OffsetAmount),
            DateOffsetUnit.Years => now.AddYears(rule.OffsetAmount),
            _ => now.AddDays(rule.OffsetAmount)
        };
        return target.ToString(format, CultureInfo.CurrentCulture);
    }

    private static string EvaluateRandomDateRange(DynamicRule rule, DateTime now, Random rng)
    {
        var format = string.IsNullOrWhiteSpace(rule.DateFormat) ? "dd.MM.yyyy" : rule.DateFormat;

        var minMonth = Math.Min(rule.MinMonthOffset, rule.MaxMonthOffset);
        var maxMonth = Math.Max(rule.MinMonthOffset, rule.MaxMonthOffset);
        var monthOffset = rng.Next(minMonth, maxMonth + 1);

        var baseMonthDate = now.AddMonths(monthOffset);
        var daysInMonth = DateTime.DaysInMonth(baseMonthDate.Year, baseMonthDate.Month);

        var minDay = Math.Clamp(Math.Min(rule.MinDay, rule.MaxDay), 1, daysInMonth);
        var maxDay = Math.Clamp(Math.Max(rule.MinDay, rule.MaxDay), 1, daysInMonth);
        var chosenDay = rng.Next(minDay, maxDay + 1);

        var target = new DateTime(baseMonthDate.Year, baseMonthDate.Month, chosenDay);
        return target.ToString(format, CultureInfo.CurrentCulture);
    }

    private static string EvaluateCustomPattern(DynamicRule rule, DateTime now, Random rng)
    {
        if (string.IsNullOrWhiteSpace(rule.Pattern))
            return string.Empty;

        var result = rule.Pattern;

        // 1. {today:format} or {today}
        result = Regex.Replace(result, @"\{today(?::(?<fmt>[^}]+))?\}", m =>
        {
            var fmt = m.Groups["fmt"].Success ? m.Groups["fmt"].Value : "dd.MM.yyyy";
            return now.ToString(fmt, CultureInfo.CurrentCulture);
        }, RegexOptions.IgnoreCase);

        // 2. {date:+30d:format} or {date:+2m:format} or {date:-5d:format}
        result = Regex.Replace(result, @"\{date:(?<sign>[+-]?)(?<val>\d+)(?<unit>[dmy]?)(?::(?<fmt>[^}]+))?\}", m =>
        {
            var sign = m.Groups["sign"].Value == "-" ? -1 : 1;
            var val = int.Parse(m.Groups["val"].Value, CultureInfo.InvariantCulture) * sign;
            var unit = m.Groups["unit"].Success ? m.Groups["unit"].Value.ToLowerInvariant() : "d";
            var fmt = m.Groups["fmt"].Success ? m.Groups["fmt"].Value : "dd.MM.yyyy";

            var target = unit switch
            {
                "m" => now.AddMonths(val),
                "y" => now.AddYears(val),
                _ => now.AddDays(val)
            };
            return target.ToString(fmt, CultureInfo.CurrentCulture);
        }, RegexOptions.IgnoreCase);

        // 3. {random:option1|option2|option3}
        result = Regex.Replace(result, @"\{random:(?<opts>[^}]+)\}", m =>
        {
            var options = m.Groups["opts"].Value.Split('|', StringSplitOptions.RemoveEmptyEntries);
            if (options.Length == 0) return string.Empty;
            return options[rng.Next(options.Length)].Trim();
        }, RegexOptions.IgnoreCase);

        // 4. {rand_num:min..max} or {random_number:min..max}
        result = Regex.Replace(result, @"\{(?:rand_num|random_number):(?<min>\d+)\.\.(?<max>\d+)\}", m =>
        {
            var min = int.Parse(m.Groups["min"].Value, CultureInfo.InvariantCulture);
            var max = int.Parse(m.Groups["max"].Value, CultureInfo.InvariantCulture);
            var actualMin = Math.Min(min, max);
            var actualMax = Math.Max(min, max);
            return rng.Next(actualMin, actualMax + 1).ToString(CultureInfo.InvariantCulture);
        }, RegexOptions.IgnoreCase);

        // 5. {random_date:minM..maxM:minD..maxD:format}
        result = Regex.Replace(result, @"\{random_date:(?<minM>[+-]?\d+)\.\.(?<maxM>[+-]?\d+):(?<minD>\d+)\.\.(?<maxD>\d+)(?::(?<fmt>[^}]+))?\}", m =>
        {
            var minM = int.Parse(m.Groups["minM"].Value, CultureInfo.InvariantCulture);
            var maxM = int.Parse(m.Groups["maxM"].Value, CultureInfo.InvariantCulture);
            var minD = int.Parse(m.Groups["minD"].Value, CultureInfo.InvariantCulture);
            var maxD = int.Parse(m.Groups["maxD"].Value, CultureInfo.InvariantCulture);
            var fmt = m.Groups["fmt"].Success ? m.Groups["fmt"].Value : "dd.MM.yyyy";

            var mOffset = rng.Next(Math.Min(minM, maxM), Math.Max(minM, maxM) + 1);
            var baseMonth = now.AddMonths(mOffset);
            var days = DateTime.DaysInMonth(baseMonth.Year, baseMonth.Month);
            var day = rng.Next(Math.Clamp(Math.Min(minD, maxD), 1, days), Math.Clamp(Math.Max(minD, maxD), 1, days) + 1);
            return new DateTime(baseMonth.Year, baseMonth.Month, day).ToString(fmt, CultureInfo.CurrentCulture);
        }, RegexOptions.IgnoreCase);

        return result;
    }

    private static DynamicRule ParseCompactOffsetRule(string spec)
    {
        // e.g. "+30d:dd.MM.yyyy" or "30:Months:yyyy-MM-dd"
        var parts = spec.Split(':', 3);
        var rule = new DynamicRule { Kind = DynamicRuleKind.OffsetDate };

        if (parts.Length > 0)
        {
            var rawOffset = parts[0].Trim();
            if (rawOffset.EndsWith('d') || rawOffset.EndsWith('D'))
            {
                if (int.TryParse(rawOffset[..^1], out var d)) rule.OffsetAmount = d;
                rule.OffsetUnit = DateOffsetUnit.Days;
            }
            else if (rawOffset.EndsWith('m') || rawOffset.EndsWith('M'))
            {
                if (int.TryParse(rawOffset[..^1], out var m)) rule.OffsetAmount = m;
                rule.OffsetUnit = DateOffsetUnit.Months;
            }
            else if (rawOffset.EndsWith('y') || rawOffset.EndsWith('Y'))
            {
                if (int.TryParse(rawOffset[..^1], out var y)) rule.OffsetAmount = y;
                rule.OffsetUnit = DateOffsetUnit.Years;
            }
            else if (int.TryParse(rawOffset, out var val))
            {
                rule.OffsetAmount = val;
            }
        }

        if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
        {
            if (Enum.TryParse<DateOffsetUnit>(parts[1], true, out var u))
                rule.OffsetUnit = u;
            else
                rule.DateFormat = parts[1].Trim();
        }

        if (parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]))
        {
            rule.DateFormat = parts[2].Trim();
        }

        return rule;
    }
}
