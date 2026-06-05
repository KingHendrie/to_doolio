using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using ToDoolio.Models;
using ToDoolio.Services;

namespace ToDoolio.Services
{
    public class ConfigService : IDisposable
    {
        private static readonly string DefaultConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToDoolio", "config.json");

        public string ConfigPath { get; }
        public AppConfig Current { get; private set; } = new();

        public event Action<AppConfig>? ConfigChanged;

        private FileSystemWatcher? _watcher;

        public ConfigService(string? configPath = null)
        {
            ConfigPath = configPath ?? DefaultConfigPath;
            EnsureConfigExists();
            Load();
            ApplyLogConfig();
            StartWatching();
            LogService.Instance.Info($"Config loaded from {ConfigPath}");
        }

        private void EnsureConfigExists()
        {
            var dir = Path.GetDirectoryName(ConfigPath)!;
            Directory.CreateDirectory(dir);
            if (!File.Exists(ConfigPath))
            {
                var defaults = new AppConfig
                {
                    DataDirectory = dir
                };
                File.WriteAllText(ConfigPath, JsonSerializer.Serialize(defaults, new JsonSerializerOptions { WriteIndented = true }));
            }
        }

        private void Load()
        {
            try
            {
                var json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json);
                if (cfg != null)
                {
                    if (string.IsNullOrEmpty(cfg.DataDirectory))
                        cfg.DataDirectory = Path.GetDirectoryName(ConfigPath)!;
                    Current = cfg;
                }
            }
            catch (Exception ex)
            {
                // Keep previous config on parse error
                LogService.Instance.Warning($"Config parse failed, keeping previous values: {ex.Message}");
            }
        }

        private void ApplyLogConfig()
        {
            var logDir = Path.Combine(Current.DataDirectory, "logs");
            LogService.Initialise(logDir, Current.LogLevel);
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(ConfigPath, JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
                LogService.Instance.Info("Config saved");
            }
            catch (Exception ex)
            {
                LogService.Instance.Error("Failed to save config", ex);
            }
        }

        private void StartWatching()
        {
            var dir = Path.GetDirectoryName(ConfigPath)!;
            var file = Path.GetFileName(ConfigPath);
            _watcher = new FileSystemWatcher(dir, file)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _watcher.Changed += OnFileChanged;
        }

        private DateTime _lastReload = DateTime.MinValue;
        private void OnFileChanged(object sender, FileSystemEventArgs e)
        {
            if ((DateTime.Now - _lastReload).TotalSeconds < 1) return;
            _lastReload = DateTime.Now;

            Thread.Sleep(200); // let the writer finish
            var prevLevel = Current.LogLevel;
            Load();
            if (Current.LogLevel != prevLevel)
            {
                LogService.Instance.UpdateLevel(Current.LogLevel);
                LogService.Instance.Info($"Log level changed to {Current.LogLevel}");
            }
            LogService.Instance.Info("Config hot-reloaded");
            ConfigChanged?.Invoke(Current);
        }

        public void Dispose()
        {
            _watcher?.Dispose();
        }
    }
}
