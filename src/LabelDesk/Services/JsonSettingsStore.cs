using System.IO;
using System.Text.Json;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly IDataPathService _paths;
    private readonly IAppLog _log;

    public JsonSettingsStore(IDataPathService paths, IAppLog log)
    {
        _paths = paths;
        _log = log;
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_paths.SettingsFilePath))
                return new AppSettings { DataFolder = _paths.RootDataFolder };

            var json = File.ReadAllText(_paths.SettingsFilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions.Default) ?? new AppSettings();
            settings.DataFolder ??= _paths.RootDataFolder;
            settings.LabelSize ??= new LabelSize();
            return settings;
        }
        catch (Exception ex)
        {
            _log.Error("Failed to load settings; using defaults.", ex);
            return new AppSettings { DataFolder = _paths.RootDataFolder };
        }
    }

    public Result Save(AppSettings settings)
    {
        try
        {
            _paths.EnsureFolders();
            settings.DataFolder = _paths.RootDataFolder;
            var json = JsonSerializer.Serialize(settings, JsonOptions.Default);
            File.WriteAllText(_paths.SettingsFilePath, json);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _log.Error("Failed to save settings.", ex);
            return Result.Failure(ErrorKeys.SaveSettings);
        }
    }
}
