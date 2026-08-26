namespace LabelDesk.Models;

public sealed class AppSettings
{
    public string Language { get; set; } = "en";
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.Auto;
    public string? PrinterName { get; set; }
    public LabelSize LabelSize { get; set; } = new();
    public List<LabelSize> CustomLabelSizes { get; set; } = [];
    public string? DataFolder { get; set; }
    public int DefaultCopies { get; set; } = 1;
    public BarcodeInputMode BarcodeInputMode { get; set; } = BarcodeInputMode.Scanner;
    public bool PreferEan13 { get; set; } = true;
    public bool AllowCode128 { get; set; } = true;
    public int HistoryRetentionDays { get; set; } = 90;
    public StorageMode StorageMode { get; set; } = StorageMode.LocalFiles;
    public int AutoThemeLightStartHour { get; set; } = 6;
    public int AutoThemeLightEndHour { get; set; } = 18;
}
