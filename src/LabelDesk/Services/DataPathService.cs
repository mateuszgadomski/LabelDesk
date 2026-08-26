using System.IO;
namespace LabelDesk.Services;

public sealed class DataPathService : IDataPathService
{
    public DataPathService(string? rootOverride = null)
    {
        RootDataFolder = string.IsNullOrWhiteSpace(rootOverride)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LabelDesk", "Data")
            : rootOverride;
    }

    public string RootDataFolder { get; }
    public string ProductsFolder => Path.Combine(RootDataFolder, "Products");
    public string ProductTypesFolder => Path.Combine(RootDataFolder, "ProductTypes");
    public string HistoryFolder => Path.Combine(RootDataFolder, "History");
    public string SettingsFilePath => Path.Combine(RootDataFolder, "settings.json");
    public string LogsFolder => Path.Combine(RootDataFolder, "Logs");

    public string GetProductTypeFolder(string typeId) =>
        Path.Combine(ProductTypesFolder, Sanitize(typeId));

    public string GetProductFilePath(string barcode) =>
        Path.Combine(ProductsFolder, $"{Sanitize(barcode)}.json");

    public void EnsureFolders()
    {
        Directory.CreateDirectory(RootDataFolder);
        Directory.CreateDirectory(ProductsFolder);
        Directory.CreateDirectory(ProductTypesFolder);
        Directory.CreateDirectory(HistoryFolder);
        Directory.CreateDirectory(LogsFolder);
    }

    private static string Sanitize(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return value.Trim();
    }
}
