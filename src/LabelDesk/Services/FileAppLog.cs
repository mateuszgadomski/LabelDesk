using System.IO;
namespace LabelDesk.Services;

public sealed class FileAppLog : IAppLog
{
    private readonly IDataPathService _paths;
    private readonly object _gate = new();

    public FileAppLog(IDataPathService paths)
    {
        _paths = paths;
    }

    public void Info(string message) => Write("INF", message, null);
    public void Warn(string message) => Write("WRN", message, null);
    public void Error(string message, Exception? exception = null) => Write("ERR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        try
        {
            _paths.EnsureFolders();
            var line = $"{DateTimeOffset.UtcNow:O} [{level}] {message}";
            if (exception is not null)
                line += $" | {exception.GetType().Name}: {exception.Message}";

            var path = Path.Combine(_paths.LogsFolder, $"{DateTime.Now:yyyy-MM-dd}.log");
            lock (_gate)
            {
                File.AppendAllText(path, line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging must never crash the app.
        }
    }
}
