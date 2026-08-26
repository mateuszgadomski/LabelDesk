namespace LabelDesk.Ui;

public enum TipGuideLayout
{
    Rail,
    Banner
}

public sealed class TipGuideItem
{
    public TipGuideItem(string text, string marker = "-", bool emphasize = false, string? title = null, bool showDivider = true)
    {
        Text = text;
        Marker = marker;
        Emphasize = emphasize;
        Title = title;
        ShowDivider = showDivider;
    }

    public string Marker { get; }
    public string Text { get; }
    public bool Emphasize { get; }
    public string? Title { get; }
    public bool HasTitle => !string.IsNullOrWhiteSpace(Title);
    public bool ShowDivider { get; set; } = true;
}
