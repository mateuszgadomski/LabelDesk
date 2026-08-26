namespace LabelDesk.Models;

public enum DynamicRuleKind
{
    RandomText,
    CurrentDate,
    OffsetDate,
    RandomDateRange,
    CustomPattern
}

public enum DateOffsetUnit
{
    Days,
    Months,
    Years
}

public sealed class DynamicRule
{
    public DynamicRuleKind Kind { get; set; } = DynamicRuleKind.RandomText;

    /// <summary>Text variants for RandomText mode (e.g. phrases or greetings).</summary>
    public List<string> Options { get; set; } = [];

    /// <summary>Date format string (e.g. "dd.MM.yyyy", "yyyy-MM-dd").</summary>
    public string DateFormat { get; set; } = "dd.MM.yyyy";

    /// <summary>Offset value for OffsetDate mode.</summary>
    public int OffsetAmount { get; set; } = 30;

    /// <summary>Offset unit for OffsetDate mode (Days, Months, Years).</summary>
    public DateOffsetUnit OffsetUnit { get; set; } = DateOffsetUnit.Days;

    /// <summary>Minimum month offset from current date for RandomDateRange mode.</summary>
    public int MinMonthOffset { get; set; } = 1;

    /// <summary>Maximum month offset from current date for RandomDateRange mode.</summary>
    public int MaxMonthOffset { get; set; } = 4;

    /// <summary>Minimum day of the month for RandomDateRange mode (1-31).</summary>
    public int MinDay { get; set; } = 1;

    /// <summary>Maximum day of the month for RandomDateRange mode (1-31).</summary>
    public int MaxDay { get; set; } = 28;

    /// <summary>Template string with tokens for CustomPattern mode.</summary>
    public string Pattern { get; set; } = string.Empty;

    public DynamicRule Clone() => new()
    {
        Kind = Kind,
        Options = [.. Options],
        DateFormat = DateFormat,
        OffsetAmount = OffsetAmount,
        OffsetUnit = OffsetUnit,
        MinMonthOffset = MinMonthOffset,
        MaxMonthOffset = MaxMonthOffset,
        MinDay = MinDay,
        MaxDay = MaxDay,
        Pattern = Pattern
    };
}

