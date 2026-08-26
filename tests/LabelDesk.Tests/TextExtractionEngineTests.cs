using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;
using Xunit;

namespace LabelDesk.Tests;

public class TextExtractionEngineTests
{
    private readonly TextExtractionEngine _engine = new();

    [Fact]
    public void EntireValue_ReturnsTrimmedInput()
    {
        var rule = new TextExtractionRule { RuleType = ExtractionRuleType.EntireValue };
        var result = _engine.Extract("  Herbata Earl Grey  ", rule);
        result.Should().Be("Herbata Earl Grey");
    }

    [Fact]
    public void FixedValue_ReturnsFallbackValue_RegardlessOfInput()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.FixedValue,
            FallbackValue = "50g"
        };
        var result = _engine.Extract("100g", rule);
        result.Should().Be("50g");

        var resultEmpty = _engine.Extract(null, rule);
        resultEmpty.Should().Be("50g");
    }

    [Fact]
    public void AfterText_ExtractsContentAfterMarker()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.AfterText,
            StartMarker = "Skład:"
        };

        var result = _engine.Extract("Opis produktu. Skład: herbata czarna, skórka pomarańczy, aromat.", rule);
        result.Should().Be("herbata czarna, skórka pomarańczy, aromat.");
    }

    [Fact]
    public void AfterText_ExtractsIngredients_FromHtmlDescriptionWithSubsequentSections()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.AfterText,
            StartMarker = "Skład:"
        };

        var html = @"<p>Wyrazista <strong>czarna herbata</strong> spotyka się z orzeźwiającą trawą.</p>
<p><strong>Skład:</strong> Herbata czarna Indyjska FBOP Fine, trawa cytrynowa, kwiat bzu, lawenda</p>
<p><strong>Sposób przygotowania:</strong></p>
<ul><li>Czas parzenia: 3-5 minut</li></ul>";

        var result = _engine.Extract(html, rule);
        result.Should().Be("Herbata czarna Indyjska FBOP Fine, trawa cytrynowa, kwiat bzu, lawenda");
    }

    [Fact]
    public void BetweenTexts_ExtractsIngredients_FromHtmlDescription()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.BetweenTexts,
            StartMarker = "Skład:",
            EndMarker = "Sposób przygotowania:"
        };

        var html = @"<p><strong>Skład:</strong> Herbata czarna Yunnan Black, mango kandyz, ananas.</p>
<p><strong>Sposób przygotowania:</strong> 3-5 minut</p>";

        var result = _engine.Extract(html, rule);
        result.Should().Be("Herbata czarna Yunnan Black, mango kandyz, ananas.");
    }

    [Fact]
    public void AfterText_WithWordLimit_ExtractsSpecifiedNumberOfWords()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.AfterText,
            StartMarker = "Nazwa:",
            WordCount = 2
        };

        var result = _engine.Extract("Katalog: Nazwa: Malinowe Marzenie herbata owocowa 100g", rule);
        result.Should().Be("Malinowe Marzenie");
    }

    [Fact]
    public void BetweenTexts_ExtractsContentBetweenMarkers()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.BetweenTexts,
            StartMarker = "Skład:",
            EndMarker = "Kraj:"
        };

        var input = "Herbata aromatyzowana. Skład: czarna herbata, płatki róży. Kraj: Sri Lanka.";
        var result = _engine.Extract(input, rule);
        result.Should().Be("czarna herbata, płatki róży.");
    }

    [Fact]
    public void RemovePrefix_StripsPrefixCaseInsensitively()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.RemovePrefix,
            PrefixToRemove = "Herbata Czarna "
        };

        var result = _engine.Extract("herbata czarna Rafaello Malinowe", rule);
        result.Should().Be("Rafaello Malinowe");
    }

    [Fact]
    public void WordSlice_SkipsAndTakesWords()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.WordSlice,
            SkipWords = 1,
            WordCount = 2
        };

        var result = _engine.Extract("Kawa Arabica Kolumbia Supremo 250g", rule);
        result.Should().Be("Arabica Kolumbia");
    }

    [Fact]
    public void Regex_ExtractsMatchedNamedGroup()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.Regex,
            RegexPattern = @"Masa:\s*(?<val>\d+\s*g)"
        };

        var result = _engine.Extract("Opis: Herbata liściasta. Masa: 150 g. Data: 2026.", rule);
        result.Should().Be("150 g");
    }

    [Fact]
    public void FallbackValue_UsedWhenExtractionEmpty()
    {
        var rule = new TextExtractionRule
        {
            RuleType = ExtractionRuleType.AfterText,
            StartMarker = "BrakującyMarker:",
            FallbackValue = "Domyślna wartość"
        };

        var result = _engine.Extract("Jakiś tekst bez markera", rule);
        result.Should().Be("Domyślna wartość");
    }

    [Fact]
    public void FileTableReader_ParseCsvDocument_HandlesMultilineQuotedFieldsCorrectly()
    {
        var csv = "id,name,description,ean\n" +
                  "1,Herbata 1,\"<p>Opis wiersz 1</p>\n<p>Skład: malina</p>\",5901234567890\n" +
                  "2,Herbata 2,\"<p>Opis wiersz 2</p>\",5909876543210\n";

        var records = FileTableReader.ParseCsvDocument(csv, ',');
        records.Should().HaveCount(3); // 1 header + 2 data rows
        records[0].Should().Equal("id", "name", "description", "ean");
        records[1][1].Should().Be("Herbata 1");
        records[1][2].Should().Contain("Skład: malina");
        records[1][3].Should().Be("5901234567890");
        records[2][1].Should().Be("Herbata 2");
        records[2][3].Should().Be("5909876543210");
    }
}

