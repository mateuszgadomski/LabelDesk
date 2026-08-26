namespace LabelDesk.Models;

public enum LabelSizeCategory
{
    ThermalRoll,
    StandardSheet,
    Custom
}

public sealed record LabelSizePreset(
    string Id,
    double WidthMm,
    double HeightMm,
    LabelSizeCategory Category,
    string DescriptionEn,
    string DescriptionPl
);

public sealed class LabelSizeOption
{
    public required string Id { get; init; }
    public double WidthMm { get; init; }
    public double HeightMm { get; init; }
    public bool IsCustomChooser { get; init; }
    public bool IsUserDefined { get; init; }
    public LabelSizeCategory Category { get; init; } = LabelSizeCategory.ThermalRoll;
    public string DisplayName { get; set; } = string.Empty;

    public bool Matches(double widthMm, double heightMm) =>
        !IsCustomChooser
        && Math.Abs(WidthMm - widthMm) < 0.05
        && Math.Abs(HeightMm - heightMm) < 0.05;
}

public static class LabelSizeCatalog
{
    public static IReadOnlyList<LabelSizePreset> Presets { get; } =
    [
        // Thermal Roll labels (Zebra, TSC, Godex, Citizen, etc.)
        new("30x20", 30, 20, LabelSizeCategory.ThermalRoll, "Jewelry / Mini", "Jubilerska / Mini"),
        new("40x30", 40, 30, LabelSizeCategory.ThermalRoll, "Price tag / Barcode", "Cenowa / Kod"),
        new("50x30", 50, 30, LabelSizeCategory.ThermalRoll, "Product small", "Produktowa mała"),
        new("58x40", 58, 40, LabelSizeCategory.ThermalRoll, "Retail scale standard", "Waga sklepowa standard"),
        new("58x60", 58, 60, LabelSizeCategory.ThermalRoll, "Retail scale long", "Waga sklepowa długa"),
        new("70x50", 70, 50, LabelSizeCategory.ThermalRoll, "Product medium", "Produktowa średnia"),
        new("80x50", 80, 50, LabelSizeCategory.ThermalRoll, "Warehouse / Logistic", "Magazynowa"),
        new("100x70", 100, 70, LabelSizeCategory.ThermalRoll, "Product large", "Produktowa duża"),
        new("100x100", 100, 100, LabelSizeCategory.ThermalRoll, "Square label", "Kwadratowa"),
        new("100x150", 100, 150, LabelSizeCategory.ThermalRoll, "Courier A6 standard", "Kurierska A6 standard"),
        new("4x6in", 101.6, 152.4, LabelSizeCategory.ThermalRoll, "Courier 4×6 inch", "Kurierska 4×6 cala"),

        // Standard Sheet & Epson / HP Paper formats
        new("a4", 210, 297, LabelSizeCategory.StandardSheet, "A4 (Full sheet 210×297 mm)", "A4 (Pełny arkusz 210×297 mm)"),
        new("a5", 148, 210, LabelSizeCategory.StandardSheet, "A5 (Half sheet 148×210 mm)", "A5 (Pół arkusza 148×210 mm)"),
        new("a6", 105, 148, LabelSizeCategory.StandardSheet, "A6 (Postcard 105×148 mm)", "A6 (Pocztówka 105×148 mm)"),
        new("a7", 74, 105, LabelSizeCategory.StandardSheet, "A7 (Mini sheet 74×105 mm)", "A7 (Mini arkusz 74×105 mm)"),
        new("100x150_photo", 100, 150, LabelSizeCategory.StandardSheet, "Photo 10×15 cm (Epson tray)", "Foto 10×15 cm (Podajnik Epson)"),
        new("130x180_photo", 130, 180, LabelSizeCategory.StandardSheet, "Photo 13×18 cm (5×7\")", "Foto 13×18 cm (5×7 cala)"),
        new("90x50", 90, 50, LabelSizeCategory.StandardSheet, "Business card / Address (90×50 mm)", "Wizytówka / Etykieta adresowa (90×50 mm)"),
        new("85x55", 85, 55, LabelSizeCategory.StandardSheet, "ID Card format (85×55 mm)", "Format karty ID (85×55 mm)"),
        new("dl", 99, 210, LabelSizeCategory.StandardSheet, "DL Envelope (99×210 mm)", "Koperta DL (99×210 mm)")
    ];

    public static IReadOnlyList<(string Id, double WidthMm, double HeightMm)> BuiltIn =>
        Presets.Select(p => (p.Id, p.WidthMm, p.HeightMm)).ToList();

    public static string FormatMm(double widthMm, double heightMm) =>
        $"{Trim(widthMm)} × {Trim(heightMm)} mm";

    public static string CustomId(double widthMm, double heightMm) =>
        $"custom:{Trim(widthMm)}x{Trim(heightMm)}";

    private static string Trim(double value) =>
        value % 1 == 0 ? ((int)value).ToString() : value.ToString("0.##");
}
