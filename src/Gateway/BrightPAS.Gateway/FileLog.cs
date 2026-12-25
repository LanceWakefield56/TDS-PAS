using System.Collections.Concurrent;
using System.Globalization;

namespace BrightPAS.Gateway;

/// <summary>
/// A plain daily log file (gateway-yyyyMMdd.log) so the IT person can see every request and every refusal without extra tools.
/// Patient links carry a secret in the address, so only a token-free label of the address is ever written (PatientRoutes.LogLabel).
/// Files older than the keep period are removed.
/// </summary>
public sealed class FileLogProvider(string folder, int keepDays) : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _lines = new();
    private readonly Lock _gate = new();

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    internal void Write(string line)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(folder);
                var file = Path.Combine(folder, $"gateway-{DateTime.UtcNow:yyyyMMdd}.log");
                var isNew = !File.Exists(file);
                File.AppendAllText(file, line + Environment.NewLine);
                if (isNew) Tidy();
            }
            catch (IOException) { _lines.Enqueue(line); } // never let logging stop a patient request
            catch (UnauthorizedAccessException) { _lines.Enqueue(line); }
        }
    }

    private void Tidy()
    {
        foreach (var f in Directory.GetFiles(folder, "gateway-*.log"))
            if (File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-keepDays))
                try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    public void Dispose() { }

    /// <summary>Writes one category of log lines to the gateway's log file.</summary>
    private sealed class FileLogger(FileLogProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            if (!category.StartsWith("BrightPAS", StringComparison.Ordinal) && logLevel < LogLevel.Warning) return;
            var level = logLevel switch { LogLevel.Warning => "WARN ", LogLevel.Error or LogLevel.Critical => "ERROR", _ => "INFO " };
            var line = $"{DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss'Z'", CultureInfo.InvariantCulture)} {level} {formatter(state, exception)}";
            if (exception is not null) line += $" | {exception.GetType().Name}: {exception.Message}";
            owner.Write(line);
        }
    }
}
