using System.IO;
using System.Text;

namespace Hannah;

internal enum ActivityLevel { Info, Warning, Error }

internal sealed class ActivityLog
{
    private const int MaxFileBytes = 512 * 1024;
    private const int RetainedLines = 500;
    private readonly object gate = new();

    internal ActivityLog(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Hannah",
            "activity-log.txt");
    }

    internal string FilePath { get; }

    internal event Action<string>? EntryAdded;

    internal IReadOnlyList<string> LoadRecent(int maxLines = 80)
    {
        if (maxLines <= 0) return [];
        lock (gate)
        {
            try
            {
                if (!File.Exists(FilePath)) return [];
                var lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                return lines.Length <= maxLines ? lines : lines[^maxLines..];
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }
    }

    internal string Record(string message, ActivityLevel level = ActivityLevel.Info)
    {
        string clean = (message ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        string line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} [{Tag(level)}] {clean}";
        lock (gate)
        {
            try
            {
                var folder = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.AppendAllText(FilePath, line + Environment.NewLine, Encoding.UTF8);
                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > MaxFileBytes)
                {
                    var lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                    if (lines.Length > RetainedLines)
                        File.WriteAllLines(FilePath, lines[^RetainedLines..], Encoding.UTF8);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Activity logging is best-effort and must not disrupt attendance flow.
            }
        }
        EntryAdded?.Invoke(line);
        return line;
    }

    internal void Clear()
    {
        lock (gate)
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Best-effort clear.
            }
        }
    }

    private static string Tag(ActivityLevel level) => level switch
    {
        ActivityLevel.Warning => "WARN",
        ActivityLevel.Error => "ERROR",
        _ => "INFO"
    };
}
