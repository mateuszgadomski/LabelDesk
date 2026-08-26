namespace LabelDesk.Models;

public enum ExtractionRuleType
{
    EntireValue,
    FixedValue,
    AfterText,
    BetweenTexts,
    RemovePrefix,
    WordSlice,
    Regex
}

public enum DuplicateStrategy
{
    Update,
    Skip,
    Error
}

public sealed class TextExtractionRule
{
    public ExtractionRuleType RuleType { get; set; } = ExtractionRuleType.EntireValue;
    public string StartMarker { get; set; } = string.Empty;
    public string EndMarker { get; set; } = string.Empty;
    public string PrefixToRemove { get; set; } = string.Empty;
    public int WordCount { get; set; } = 0;
    public int SkipWords { get; set; } = 0;
    public string RegexPattern { get; set; } = string.Empty;
    public string FallbackValue { get; set; } = string.Empty;
    public bool TrimWhitespace { get; set; } = true;

    public TextExtractionRule Clone() => new()
    {
        RuleType = RuleType,
        StartMarker = StartMarker,
        EndMarker = EndMarker,
        PrefixToRemove = PrefixToRemove,
        WordCount = WordCount,
        SkipWords = SkipWords,
        RegexPattern = RegexPattern,
        FallbackValue = FallbackValue,
        TrimWhitespace = TrimWhitespace
    };
}

public sealed class ImportColumnMapping
{
    public string TargetFieldKey { get; set; } = string.Empty;
    public string TargetFieldDisplayName { get; set; } = string.Empty;
    public bool IsSystemField { get; set; }
    public bool IsRequired { get; set; }
    public bool IsTypeConstant { get; set; }
    public string ConstantValue { get; set; } = string.Empty;
    public string SourceColumnName { get; set; } = string.Empty;
    public TextExtractionRule Rule { get; set; } = new();
}

public sealed class ParsedTableData
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public IReadOnlyList<string> Columns { get; set; } = [];
    public IReadOnlyList<IReadOnlyDictionary<string, string>> Rows { get; set; } = [];
    public int TotalRows => Rows.Count;
}

public sealed class ImportRowResult
{
    public int RowNumber { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool Success { get; set; }
    public bool Updated { get; set; }
    public bool Skipped { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class ImportSummary
{
    public int TotalRows { get; set; }
    public int ImportedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int SkippedCount { get; set; }
    public int ErrorCount { get; set; }
    public TimeSpan Duration { get; set; }
    public IReadOnlyList<ImportRowResult> RowResults { get; set; } = [];
}

public sealed class ImportProgressInfo
{
    public int CurrentRow { get; set; }
    public int TotalRows { get; set; }
    public string CurrentItemName { get; set; } = string.Empty;
    public double ProgressPercentage => TotalRows > 0 ? (double)CurrentRow / TotalRows * 100 : 0;
}
