using System.Globalization;
using System.IO;
using System.Text.Json;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class JsonPrintHistoryRepository : IPrintHistoryRepository
{
    private readonly IDataPathService _paths;
    private readonly IAppLog _log;

    public JsonPrintHistoryRepository(IDataPathService paths, IAppLog log)
    {
        _paths = paths;
        _log = log;
    }

    public async Task AddAsync(PrintHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        try
        {
            _paths.EnsureFolders();
            var localDay = entry.PrintedAtUtc.ToLocalTime().Date;
            var path = GetDayPath(localDay);
            var entries = await ReadDayAsync(path, cancellationToken).ConfigureAwait(false);
            entries.Add(entry);
            await WriteDayAsync(path, entries, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Error("Failed to append print history.", ex);
        }
    }

    public async Task<IReadOnlyList<PrintHistoryEntry>> GetRecentAsync(int maxDays = 30, CancellationToken cancellationToken = default)
    {
        _paths.EnsureFolders();
        var cutoff = DateTime.Today.AddDays(-Math.Max(1, maxDays));
        var list = new List<PrintHistoryEntry>();

        foreach (var file in Directory.EnumerateFiles(_paths.HistoryFolder, "*.json"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TryParseDayFile(file, out var day))
                continue;
            if (day.Date < cutoff)
                continue;

            list.AddRange(await ReadDayAsync(file, cancellationToken).ConfigureAwait(false));
        }

        return list.OrderByDescending(e => e.PrintedAtUtc).ToList();
    }

    public Task<int> CleanupAsync(int retentionDays, CancellationToken cancellationToken = default)
    {
        _paths.EnsureFolders();
        var keepDays = Math.Max(0, retentionDays);
        var cutoff = DateTime.Today.AddDays(-keepDays);
        var deleted = 0;

        foreach (var file in Directory.EnumerateFiles(_paths.HistoryFolder, "*.json").ToList())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TryParseDayFile(file, out var day))
                continue;

            // Keep today and the last (retentionDays - 1) full days when retentionDays > 0.
            // retentionDays == 0 means delete everything including today.
            if (keepDays > 0 && day.Date >= cutoff)
                continue;

            if (TryDelete(file))
                deleted++;
        }

        return Task.FromResult(deleted);
    }

    public Task<int> ClearAllAsync(CancellationToken cancellationToken = default)
    {
        _paths.EnsureFolders();
        var deleted = 0;

        foreach (var file in Directory.EnumerateFiles(_paths.HistoryFolder, "*.json").ToList())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryDelete(file))
                deleted++;
        }

        return Task.FromResult(deleted);
    }

    private bool TryDelete(string file)
    {
        try
        {
            File.Delete(file);
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not delete history file {file}: {ex.Message}");
            return false;
        }
    }

    private static bool TryParseDayFile(string file, out DateTime day)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        return DateTime.TryParseExact(
            name,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out day);
    }

    private string GetDayPath(DateTime localDay) =>
        Path.Combine(_paths.HistoryFolder, $"{localDay:yyyy-MM-dd}.json");

    private async Task<List<PrintHistoryEntry>> ReadDayAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            return [];

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<List<PrintHistoryEntry>>(stream, JsonOptions.Default, cancellationToken)
                       .ConfigureAwait(false)
                   ?? [];
        }
        catch (Exception ex)
        {
            _log.Warn($"Corrupt history file {path}: {ex.Message}");
            return [];
        }
    }

    private static async Task WriteDayAsync(string path, List<PrintHistoryEntry> entries, CancellationToken cancellationToken)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, entries, JsonOptions.Default, cancellationToken).ConfigureAwait(false);
    }
}
