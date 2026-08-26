using LabelDesk.Models;

namespace LabelDesk.Services;

/// <summary>Shared ZPL ^BY / ^BE / ^BC sizing so preview matches print.</summary>
public static class BarcodeGeometry
{
    public const int Ean13ModuleCount = 95;
    public const int MinModuleDots = 1;
    public const int MaxModuleDots = 6;

    public static int ModuleCount(BarcodeSymbology symbology, string value) =>
        symbology == BarcodeSymbology.Ean13
            ? Ean13ModuleCount
            : Math.Clamp(11 * Math.Max(1, value.Length) + 25, 50, 220);

    /// <summary>
    /// Module width that fits the available slot (scales down with left/right insets).
    /// Floor division so bar width never exceeds the slot when slotWidth &gt;= moduleCount.
    /// </summary>
    public static int ModuleWidthDots(int slotWidthDots, int moduleCount)
    {
        moduleCount = Math.Max(1, moduleCount);
        if (slotWidthDots <= 0)
            return MinModuleDots;

        var fitted = slotWidthDots / moduleCount;
        if (fitted < MinModuleDots)
            return MinModuleDots;

        return Math.Min(fitted, MaxModuleDots);
    }

    public static int BarWidthDots(int moduleWidthDots, int moduleCount) =>
        moduleWidthDots * moduleCount;

    public static int BarHeightDots(int slotHeightDots) => Math.Max(20, slotHeightDots);

    /// <summary>Vertical band reserved under bars for human-readable digits (dots or DIPs).</summary>
    public static double HriBand(double barHeight, bool showHri)
    {
        if (!showHri)
            return 0;
        // ~28% of the barcode slot so digits stay readable on thermal labels.
        return Math.Clamp(barHeight * 0.28, 14, 48);
    }

    /// <summary>Font size for HRI digits; sized to nearly fill the HRI band.</summary>
    public static double HriFontSize(double hriBand) =>
        Math.Clamp(hriBand * 0.92, 12, 40);

    public static int AlignedOriginX(LabelTextAlignment alignment, int slotX, int slotWidthDots, int barWidthDots) =>
        alignment switch
        {
            LabelTextAlignment.Center => slotX + Math.Max(0, (slotWidthDots - barWidthDots) / 2),
            LabelTextAlignment.Right => Math.Max(slotX, slotX + slotWidthDots - barWidthDots),
            _ => slotX
        };

    public static int AlignedOriginY(
        LabelVerticalAlignment alignment,
        int slotY,
        int slotHeightDots,
        int contentHeightDots) =>
        alignment switch
        {
            LabelVerticalAlignment.Center => slotY + Math.Max(0, (slotHeightDots - contentHeightDots) / 2),
            LabelVerticalAlignment.Bottom => Math.Max(slotY, slotY + slotHeightDots - contentHeightDots),
            _ => slotY
        };

    /// <summary>
    /// <paramref name="FitScale"/> is &lt; 1 only when the slot is narrower than a 1-dot module
    /// symbol (extreme margins); preview/PDF shrink to fit, ZPL still uses integer module.
    /// </summary>
    public static (int Module, int ModuleCount, int BarWidth, int BarHeight, double FitScale) Measure(
        BarcodeSymbology symbology,
        string value,
        int slotWidthDots,
        int slotHeightDots)
    {
        var modules = ModuleCount(symbology, value);
        var module = ModuleWidthDots(slotWidthDots, modules);
        var barWidth = BarWidthDots(module, modules);
        var fitScale = barWidth > slotWidthDots && barWidth > 0
            ? (double)slotWidthDots / barWidth
            : 1.0;
        return (module, modules, barWidth, BarHeightDots(slotHeightDots), fitScale);
    }
}
