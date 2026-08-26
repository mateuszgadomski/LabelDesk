using System.Globalization;
using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class DynamicFieldServiceTests
{
    private class FakeLocalization : ILocalizationService
    {
        public string CurrentLanguage { get; set; } = "pl";
        public event EventHandler? LanguageChanged { add { } remove { } }
        public void SetLanguage(string language) => CurrentLanguage = language;
        public string Get(string key) => key;
        public string Get(string key, params object[] args) => args.Length > 0 ? $"{key} ({string.Join(", ", args)})" : key;
        public string GetFieldLabel(string key, string? fallbackDisplayName = null) => fallbackDisplayName ?? key;
        public string LocalizeMessage(string? messageOrKey) => messageOrKey ?? string.Empty;
    }

    private readonly DynamicFieldService _service = new();
    private readonly FakeLocalization _loc = new();

    [Fact]
    public void Evaluate_RandomText_selects_from_options()
    {
        var field = new LabelField { Key = "quote", Role = LabelFieldRole.Dynamic };
        var rule = new DynamicRule
        {
            Kind = DynamicRuleKind.RandomText,
            Options = ["Opcja 1", "Opcja 2", "Opcja 3"]
        };
        var ruleSpec = _service.FormatRule(rule);

        var rng = new Random(42);
        var result = _service.Evaluate(field, ruleSpec, random: rng);

        rule.Options.Should().Contain(result);
    }

    [Fact]
    public void Evaluate_CurrentDate_returns_formatted_date()
    {
        var field = new LabelField { Key = "print_date", Role = LabelFieldRole.Dynamic };
        var rule = new DynamicRule
        {
            Kind = DynamicRuleKind.CurrentDate,
            DateFormat = "yyyy-MM-dd"
        };
        var ruleSpec = _service.FormatRule(rule);
        var refDate = new DateTime(2026, 8, 25);

        var result = _service.Evaluate(field, ruleSpec, referenceDate: refDate);

        result.Should().Be("2026-08-25");
    }

    [Fact]
    public void Evaluate_OffsetDate_adds_days()
    {
        var field = new LabelField { Key = "expiry", Role = LabelFieldRole.Dynamic };
        var rule = new DynamicRule
        {
            Kind = DynamicRuleKind.OffsetDate,
            OffsetAmount = 30,
            OffsetUnit = DateOffsetUnit.Days,
            DateFormat = "dd.MM.yyyy"
        };
        var ruleSpec = _service.FormatRule(rule);
        var refDate = new DateTime(2026, 8, 25);

        var result = _service.Evaluate(field, ruleSpec, referenceDate: refDate);

        result.Should().Be("24.09.2026");
    }

    [Fact]
    public void Evaluate_OffsetDate_adds_months()
    {
        var field = new LabelField { Key = "expiry", Role = LabelFieldRole.Dynamic };
        var rule = new DynamicRule
        {
            Kind = DynamicRuleKind.OffsetDate,
            OffsetAmount = 3,
            OffsetUnit = DateOffsetUnit.Months,
            DateFormat = "dd.MM.yyyy"
        };
        var ruleSpec = _service.FormatRule(rule);
        var refDate = new DateTime(2026, 8, 25);

        var result = _service.Evaluate(field, ruleSpec, referenceDate: refDate);

        result.Should().Be("25.11.2026");
    }

    [Fact]
    public void Evaluate_RandomDateRange_generates_date_within_bounds()
    {
        var field = new LabelField { Key = "random_expiry", Role = LabelFieldRole.Dynamic };
        var rule = new DynamicRule
        {
            Kind = DynamicRuleKind.RandomDateRange,
            MinMonthOffset = 1,
            MaxMonthOffset = 4,
            MinDay = 1,
            MaxDay = 28,
            DateFormat = "yyyy-MM-dd"
        };
        var ruleSpec = _service.FormatRule(rule);
        var refDate = new DateTime(2026, 8, 25);

        for (var i = 0; i < 20; i++)
        {
            var result = _service.Evaluate(field, ruleSpec, referenceDate: refDate);
            DateTime.TryParse(result, out var parsed).Should().BeTrue();
            parsed.Day.Should().BeInRange(1, 28);
            parsed.Year.Should().Be(2026);
            parsed.Month.Should().BeInRange(9, 12);
        }
    }

    [Fact]
    public void Evaluate_CustomPattern_replaces_tokens_properly()
    {
        var field = new LabelField { Key = "custom_label", Role = LabelFieldRole.Dynamic };
        var rule = new DynamicRule
        {
            Kind = DynamicRuleKind.CustomPattern,
            Pattern = "Dziś: {today:yyyy-MM-dd} | Ważne: {date:+30d:dd.MM.yyyy} | Kod: {rand_num:100..999} | {random:WariantA|WariantA}"
        };
        var ruleSpec = _service.FormatRule(rule);
        var refDate = new DateTime(2026, 8, 25);

        var result = _service.Evaluate(field, ruleSpec, referenceDate: refDate);

        result.Should().StartWith("Dziś: 2026-08-25 | Ważne: 24.09.2026 | Kod: ");
        result.Should().EndWith("| WariantA");
    }

    [Fact]
    public void ParseRule_handles_plain_multiline_text()
    {
        var multiline = "Miłego dnia!\nŚwietnie dziś wyglądasz!\nSmacznego!";
        var rule = _service.ParseRule(multiline);

        rule.Kind.Should().Be(DynamicRuleKind.RandomText);
        rule.Options.Should().HaveCount(3);
        rule.Options.Should().Contain("Miłego dnia!");
        rule.Options.Should().Contain("Smacznego!");
    }

    [Fact]
    public void ParseRule_handles_compact_prefix()
    {
        var compact = "today:yyyy-MM-dd";
        var rule = _service.ParseRule(compact);

        rule.Kind.Should().Be(DynamicRuleKind.CurrentDate);
        rule.DateFormat.Should().Be("yyyy-MM-dd");
    }

    [Fact]
    public void GetSummary_returns_human_readable_descriptions()
    {
        var ruleRandom = new DynamicRule { Kind = DynamicRuleKind.RandomText, Options = ["A", "B", "C"] };
        var summaryRandom = _service.GetSummary(ruleRandom, _loc);
        summaryRandom.Should().Contain("3");

        var ruleCurrentDate = new DynamicRule { Kind = DynamicRuleKind.CurrentDate, DateFormat = "dd.MM.yyyy" };
        var summaryCurrent = _service.GetSummary(ruleCurrentDate, _loc);
        summaryCurrent.Should().Contain("dd.MM.yyyy");

        var ruleOffset = new DynamicRule { Kind = DynamicRuleKind.OffsetDate, OffsetAmount = 30, OffsetUnit = DateOffsetUnit.Days, DateFormat = "dd.MM.yyyy" };
        var summaryOffset = _service.GetSummary(ruleOffset, _loc);
        summaryOffset.Should().Contain("30");
    }
}
