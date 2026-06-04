using System;
using System.IO;

namespace ToDoolio.Services
{
    public enum LogLevel { Debug = 0, Info = 1, Warning = 2, Error = 3, None = 99 }

    public sealed class LogService : IDisposable
    {
        private static LogService? _instance;
        public static LogService Instance => _instance ?? throw new InvalidOperationException("LogService not initialised.");

        private readonly string _logDir;
        private LogLevel _level;
        private readonly object _lock = new();
        private StreamWriter? _writer;
        private string _currentLogFile = string.Empty;

        public static void Initialise(string logDirectory, string logLevel)
        {
            _instance?.Dispose();
            _instance = new LogService(logDirectory, logLevel);
        }

        private LogService(string logDirectory, string logLevel)
        {
            _logDir = logDirectory;
            Directory.CreateDirectory(_logDir);
            _level = ParseLevel(logLevel);
            OpenWriter();
        }

        public void UpdateLevel(string logLevel)
        {
            lock (_lock)
                _level = ParseLevel(logLevel);
        }

        public void Debug(string message) => Write(LogLevel.Debug, message);
        public void Info(string message) => Write(LogLevel.Info, message);
        public void Warning(string message) => Write(LogLevel.Warning, message);
        public void Error(string message, Exception? ex = null) =>
            Write(LogLevel.Error, ex == null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}");

        private void Write(LogLevel level, string message)
        {
            if (level < _level) return;

            var now = DateTime.Now;
            var line = $"[{now:yyyy-MM-dd HH:mm:ss}] [{level.ToString().ToUpper(),-7}] {message}";

            lock (_lock)
            {
                RotateIfNeeded(now);
                try
                {
                    _writer?.WriteLine(line);
                    _writer?.Flush();
                }
                catch { /* never crash the app over logging */ }
            }
        }

        private void RotateIfNeeded(DateTime now)
        {
            // One log file per month: todoolio_2026-06.log
            var expectedFile = Path.Combine(_logDir, $"todoolio_{now:yyyy-MM}.log");
            if (_currentLogFile == expectedFile) return;

            _writer?.Dispose();
            OpenWriter(expectedFile);
        }

        private void OpenWriter(string? path = null)
        {
            var now = DateTime.Now;
            path ??= Path.Combine(_logDir, $"todoolio_{now:yyyy-MM}.log");
            _currentLogFile = path;
            _writer = new StreamWriter(path, append: true) { AutoFlush = false };
        }

        private static LogLevel ParseLevel(string raw) =>
            Enum.TryParse<LogLevel>(raw, ignoreCase: true, out var lvl) ? lvl : LogLevel.Info;

        public void Dispose()
        {
            lock (_lock)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }
    }
}
