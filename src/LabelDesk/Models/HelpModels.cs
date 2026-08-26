using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LabelDesk.Models;

public sealed record HelpStepItem(string Title, string Description);

public sealed record HelpShortcutItem(string KeyCombo, string Description);

public sealed class HelpTopicItem
{
    public string Id { get; init; } = string.Empty;
    public string Index { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ShortTag { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<HelpStepItem> Steps { get; init; } = [];
    public IReadOnlyList<HelpShortcutItem> Shortcuts { get; init; } = [];
    public IReadOnlyList<string> Tips { get; init; } = [];
    public string? ExampleNote { get; init; }
}

public sealed record WhatsNewFeature(string Title, string Benefit, string HowToUse);

public sealed class WhatsNewReleaseItem
{
    public string Version { get; init; } = string.Empty;
    public string ReleaseDate { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Tagline { get; init; } = string.Empty;
    public IReadOnlyList<WhatsNewFeature> Features { get; init; } = [];
    public IReadOnlyList<string> OperatorTips { get; init; } = [];
}

