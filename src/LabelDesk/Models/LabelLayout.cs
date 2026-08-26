namespace LabelDesk.Models;

public sealed class LabelLayout
{
    public const double DefaultMarginPercent = 4;
    public const double MaxMarginPercent = 20;
    public const double DefaultGapPercent = 4;
    public const int MaxColumns = 4;

    public double DesignWidthMm { get; set; } = 100;
    public double DesignHeightMm { get; set; } = 100;
    public int DesignDpi { get; set; } = 203;

    /// <summary>Legacy uniform margin (%). Copied onto any unset per-side margin in EnsureMargin().</summary>
    public double MarginPercent { get; set; } = DefaultMarginPercent;

    /// <summary>Top inset as % of design height. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginTopPercent { get; set; }

    /// <summary>Bottom inset as % of design height. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginBottomPercent { get; set; }

    /// <summary>Left inset as % of design width. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginLeftPercent { get; set; }

    /// <summary>Right inset as % of design width. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginRightPercent { get; set; }

    /// <summary>Vertical space between rows as % of content height.</summary>
    public double RowGapPercent { get; set; } = 2;

    /// <summary>Horizontal space between columns as % of content width (default for rows).</summary>
    public double ColumnGapPercent { get; set; } = DefaultGapPercent;

    /// <summary>Where the packed row stack sits in the content band (Top / Center / Bottom).</summary>
    public LabelVerticalAlignment VerticalAlignment { get; set; } = LabelVerticalAlignment.Center;

    /// <summary>Row-based layout (preferred).</summary>
    public List<LayoutRow> Rows { get; set; } = [];

    /// <summary>Legacy flat elements; migrated into Rows by Normalize().</summary>
    public List<LayoutElement> Elements { get; set; } = [];

    public double ClampedMarginTopPercent => ClampMargin(MarginTopPercent ?? MarginPercent);
    public double ClampedMarginBottomPercent => ClampMargin(MarginBottomPercent ?? MarginPercent);
    public double ClampedMarginLeftPercent => ClampMargin(MarginLeftPercent ?? MarginPercent);
    public double ClampedMarginRightPercent => ClampMargin(MarginRightPercent ?? MarginPercent);

    /// <summary>Legacy helper: average of horizontal sides (for old call sites).</summary>
    public double ClampedMarginPercent =>
        (ClampedMarginLeftPercent + ClampedMarginRightPercent) / 2.0;

    public double MarginLeftMm => DesignWidthMm * ClampedMarginLeftPercent / 100.0;
    public double MarginRightMm => DesignWidthMm * ClampedMarginRightPercent / 100.0;
    public double MarginTopMm => DesignHeightMm * ClampedMarginTopPercent / 100.0;
    public double MarginBottomMm => DesignHeightMm * ClampedMarginBottomPercent / 100.0;

    public double MarginWidthMm => (MarginLeftMm + MarginRightMm) / 2.0;
    public double MarginHeightMm => (MarginTopMm + MarginBottomMm) / 2.0;

    public double ContentWidthMm => Math.Max(0.1, DesignWidthMm - MarginLeftMm - MarginRightMm);
    public double ContentHeightMm => Math.Max(0.1, DesignHeightMm - MarginTopMm - MarginBottomMm);

    public void EnsureMargin()
    {
        MarginPercent = ClampMargin(MarginPercent < 0 ? DefaultMarginPercent : MarginPercent);
        MarginTopPercent = ClampMargin(MarginTopPercent ?? MarginPercent);
        MarginBottomPercent = ClampMargin(MarginBottomPercent ?? MarginPercent);
        MarginLeftPercent = ClampMargin(MarginLeftPercent ?? MarginPercent);
        MarginRightPercent = ClampMargin(MarginRightPercent ?? MarginPercent);
        // Keep legacy field in sync with left for older readers.
        MarginPercent = ClampedMarginLeftPercent;
        RowGapPercent = Math.Clamp(RowGapPercent, 0, 20);
        ColumnGapPercent = Math.Clamp(ColumnGapPercent, 0, 20);
        if (!Enum.IsDefined(VerticalAlignment))
            VerticalAlignment = LabelVerticalAlignment.Center;
    }

    private static double ClampMargin(double value) => Math.Clamp(value, 0, MaxMarginPercent);

    /// <summary>
    /// Pack rows using HeightPercent + RowGapPercent, then offset the stack by
    /// <see cref="VerticalAlignment"/> within the content height (updates YPercent).
    /// </summary>
    public void PackRows(IReadOnlyDictionary<string, string>? sampleValues = null)
    {
        EnsureMargin();
        if (Rows.Count == 0)
            return;

        var contentH = ContentHeightMm;
        var contentW = ContentWidthMm;
        var used = 0.0;
        foreach (var row in Rows)
        {
            row.Normalize();
            if (row.AutoHeight)
                row.HeightPercent = row.CalculateAutoHeightPercent(contentH, sampleValues, contentW);
            row.HeightPercent = Math.Clamp(row.HeightPercent, 1, 100);
            used += row.HeightPercent;
        }

        var count = Rows.Count;
        var heightSum = Rows.Sum(r => r.HeightPercent);

        if (heightSum >= 100)
        {
            var scale = 100.0 / heightSum;
            foreach (var row in Rows)
                row.HeightPercent = Math.Max(1, row.HeightPercent * scale);

            var y = 0.0;
            foreach (var row in Rows)
            {
                row.YPercent = Math.Clamp(y, 0, 100);
                if (row.YPercent + row.HeightPercent > 100)
                    row.HeightPercent = Math.Max(1, 100 - row.YPercent);
                y = row.YPercent + row.HeightPercent;
            }
            return;
        }

        var freeSpace = 100.0 - heightSum;

        switch (VerticalAlignment)
        {
            case LabelVerticalAlignment.SpaceBetween:
            {
                if (count <= 1)
                {
                    Rows[0].YPercent = 0;
                }
                else
                {
                    var gap = Math.Max(RowGapPercent, freeSpace / (count - 1));
                    var y = 0.0;
                    for (var i = 0; i < count; i++)
                    {
                        var row = Rows[i];
                        row.YPercent = Math.Clamp(y, 0, 100);
                        if (row.YPercent + row.HeightPercent > 100)
                            row.HeightPercent = Math.Max(1, 100 - row.YPercent);
                        y = row.YPercent + row.HeightPercent + gap;
                    }
                }
                break;
            }

            case LabelVerticalAlignment.SpaceAround:
            {
                var gap = freeSpace / count;
                var y = gap / 2.0;
                for (var i = 0; i < count; i++)
                {
                    var row = Rows[i];
                    row.YPercent = Math.Clamp(y, 0, 100);
                    if (row.YPercent + row.HeightPercent > 100)
                        row.HeightPercent = Math.Max(1, 100 - row.YPercent);
                    y = row.YPercent + row.HeightPercent + gap;
                }
                break;
            }

            case LabelVerticalAlignment.SpaceEvenly:
            {
                var gap = freeSpace / (count + 1);
                var y = gap;
                for (var i = 0; i < count; i++)
                {
                    var row = Rows[i];
                    row.YPercent = Math.Clamp(y, 0, 100);
                    if (row.YPercent + row.HeightPercent > 100)
                        row.HeightPercent = Math.Max(1, 100 - row.YPercent);
                    y = row.YPercent + row.HeightPercent + gap;
                }
                break;
            }

            case LabelVerticalAlignment.Bottom:
            {
                var gapTotal = RowGapPercent * Math.Max(0, count - 1);
                var totalUsed = heightSum + gapTotal;
                var offset = Math.Max(0, 100.0 - totalUsed);
                var y = offset;
                foreach (var row in Rows)
                {
                    row.YPercent = Math.Clamp(y, 0, 100);
                    if (row.YPercent + row.HeightPercent > 100)
                        row.HeightPercent = Math.Max(1, 100 - row.YPercent);
                    y = row.YPercent + row.HeightPercent + RowGapPercent;
                }
                break;
            }

            case LabelVerticalAlignment.Top:
            {
                var y = 0.0;
                foreach (var row in Rows)
                {
                    row.YPercent = Math.Clamp(y, 0, 100);
                    if (row.YPercent + row.HeightPercent > 100)
                        row.HeightPercent = Math.Max(1, 100 - row.YPercent);
                    y = row.YPercent + row.HeightPercent + RowGapPercent;
                }
                break;
            }

            default: // Center
            {
                var gapTotal = RowGapPercent * Math.Max(0, count - 1);
                var totalUsed = heightSum + gapTotal;
                var offset = Math.Max(0, 100.0 - totalUsed) / 2.0;
                var y = offset;
                foreach (var row in Rows)
                {
                    row.YPercent = Math.Clamp(y, 0, 100);
                    if (row.YPercent + row.HeightPercent > 100)
                        row.HeightPercent = Math.Max(1, 100 - row.YPercent);
                    y = row.YPercent + row.HeightPercent + RowGapPercent;
                }
                break;
            }
        }
    }

    public void Normalize()
    {
        EnsureMargin();
        if (Rows.Count > 0)
        {
            foreach (var row in Rows)
            {
                row.Normalize();
                if (row.GapPercent <= 0)
                    row.GapPercent = ColumnGapPercent;
            }

            Elements = [];
            return;
        }

        if (Elements.Count == 0)
            return;

        foreach (var element in Elements)
            element.EnsurePercents(ContentWidthMm);

        var groups = new List<List<LayoutElement>>();
        foreach (var element in Elements.OrderBy(e => e.YMm).ThenBy(e => e.XPercent))
        {
            var last = groups.LastOrDefault();
            if (last is not null && Math.Abs(last[0].YMm - element.YMm) < 0.6 && last.Count < MaxColumns)
            {
                last.Add(element);
                continue;
            }

            groups.Add([element]);
        }

        var contentH = ContentHeightMm;
        Rows = groups.Select(group =>
        {
            var yMm = group[0].YMm;
            var hMm = group.Max(e => e.HeightMm);
            var yPercent = Math.Clamp(yMm / contentH * 100.0, 0, 100);
            var heightPercent = Math.Clamp(hMm / contentH * 100.0, 1, 100 - yPercent);
            return new LayoutRow
            {
                Id = Guid.NewGuid().ToString("N")[..8],
                YPercent = Math.Round(yPercent, 1),
                HeightPercent = Math.Round(heightPercent, 1),
                GapPercent = DefaultGapPercent,
                Columns = group.Select(CloneElement).ToList()
            };
        }).ToList();

        foreach (var row in Rows)
            row.Normalize();
        Elements = [];
    }

    public LabelLayout Clone() => new()
    {
        DesignWidthMm = DesignWidthMm,
        DesignHeightMm = DesignHeightMm,
        DesignDpi = DesignDpi,
        MarginPercent = MarginPercent,
        MarginTopPercent = MarginTopPercent,
        MarginBottomPercent = MarginBottomPercent,
        MarginLeftPercent = MarginLeftPercent,
        MarginRightPercent = MarginRightPercent,
        RowGapPercent = RowGapPercent,
        ColumnGapPercent = ColumnGapPercent,
        VerticalAlignment = VerticalAlignment,
        Rows = Rows.Select(r => r.Clone()).ToList(),
        Elements = Elements.Select(e => e.Clone()).ToList()
    };

    private static LayoutElement CloneElement(LayoutElement source) => source.Clone();
}
