using System.IO;
using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class HistoryCleanupTests
{
    [Fact]
    public async Task CleanupAsync_deletes_files_older_than_retention()
    {
        var root = Path.Combine(Path.GetTempPath(), "LabelDeskTests", Guid.NewGuid().ToString("N"));
        try
        {
            var paths = new DataPathService(root);
            paths.EnsureFolders();
            var log = new FileAppLog(paths);
            var repo = new JsonPrintHistoryRepository(paths, log);

            var oldDay = DateTime.Today.AddDays(-40);
            var recentDay = DateTime.Today.AddDays(-2);
            await File.WriteAllTextAsync(Path.Combine(paths.HistoryFolder, $"{oldDay:yyyy-MM-dd}.json"), "[]");
            await File.WriteAllTextAsync(Path.Combine(paths.HistoryFolder, $"{recentDay:yyyy-MM-dd}.json"), "[]");

            var deleted = await repo.CleanupAsync(retentionDays: 30);
            deleted.Should().Be(1);
            File.Exists(Path.Combine(paths.HistoryFolder, $"{oldDay:yyyy-MM-dd}.json")).Should().BeFalse();
            File.Exists(Path.Combine(paths.HistoryFolder, $"{recentDay:yyyy-MM-dd}.json")).Should().BeTrue();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ClearAllAsync_deletes_every_history_file()
    {
        var root = Path.Combine(Path.GetTempPath(), "LabelDeskTests", Guid.NewGuid().ToString("N"));
        try
        {
            var paths = new DataPathService(root);
            paths.EnsureFolders();
            var log = new FileAppLog(paths);
            var repo = new JsonPrintHistoryRepository(paths, log);

            await File.WriteAllTextAsync(Path.Combine(paths.HistoryFolder, $"{DateTime.Today:yyyy-MM-dd}.json"), "[]");
            await File.WriteAllTextAsync(Path.Combine(paths.HistoryFolder, $"{DateTime.Today.AddDays(-1):yyyy-MM-dd}.json"), "[]");

            var deleted = await repo.ClearAllAsync();
            deleted.Should().Be(2);
            Directory.EnumerateFiles(paths.HistoryFolder, "*.json").Should().BeEmpty();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
