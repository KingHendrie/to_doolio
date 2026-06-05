using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using ToDoolio.Models;

namespace ToDoolio.Services
{
    public class ThemeService
    {
        private static readonly string ThemesDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ToDoolio", "themes");

        public event Action<ThemeDefinition>? ThemeChanged;

        public ThemeService()
        {
            EnsureThemesExist();
        }

        private void EnsureThemesExist()
        {
            Directory.CreateDirectory(ThemesDirectory);

            var darkTheme = new ThemeDefinition
            {
                Name = "Dark",
                Description = "Dark theme with Catppuccin colors",
                Background = "#1E1E2E",
                Sidebar = "#181825",
                Foreground = "#CDD6F4",
                Border = "#45475A",
                Selection = "#313244",
                Hover = "#2A2A3D",
                TextSecondary = "#A6ADC8",
                TextTertiary = "#585B70",
                Primary = "#89B4FA",
                PrimaryHover = "#B4BEFE",
                Danger = "#F38BA8",
                Success = "#A6E3A1",
                Warning = "#F9E2AF"
            };

            var lightTheme = new ThemeDefinition
            {
                Name = "Light",
                Description = "Light theme with purple accents",
                Background = "#FFFBFE",
                Sidebar = "#F5F0FE",
                Foreground = "#332E41",
                Border = "#D7D1E5",
                Selection = "#E6DFFB",
                Hover = "#EAE8F5",
                TextSecondary = "#6F6B7B",
                TextTertiary = "#9293A4",
                Primary = "#8839EF",
                PrimaryHover = "#9D4EDD",
                Danger = "#D62828",
                Success = "#06A77D",
                Warning = "#F4A259"
            };

            SaveThemeIfNotExists("Dark.json", darkTheme);
            SaveThemeIfNotExists("Light.json", lightTheme);
        }

        private void SaveThemeIfNotExists(string filename, ThemeDefinition theme)
        {
            var path = Path.Combine(ThemesDirectory, filename);
            if (!File.Exists(path))
            {
                var json = JsonSerializer.Serialize(theme, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(path, json);
            }
        }

        public ThemeDefinition? LoadTheme(string themeName)
        {
            var path = Path.Combine(ThemesDirectory, $"{themeName}.json");
            if (!File.Exists(path))
            {
                LogService.Instance.Warning($"Theme file not found: {path}");
                return null;
            }

            try
            {
                var json = File.ReadAllText(path);
                var theme = JsonSerializer.Deserialize<ThemeDefinition>(json);
                if (theme != null)
                {
                    // Fill any missing color properties with Dark theme defaults
                    theme = FillMissingColors(theme);
                    LogService.Instance.Info($"Theme loaded: {themeName}");
                    return theme;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to load theme {themeName}", ex);
            }

            return null;
        }

        public void ApplyTheme(string themeName)
        {
            var theme = LoadTheme(themeName);
            if (theme == null)
            {
                theme = LoadTheme("Dark");
                if (theme == null) return;
            }

            ApplyThemeColors(theme);
            LogService.Instance.Info($"Theme applied: {theme.Name}");
            ThemeChanged?.Invoke(theme);
        }

        private void ApplyThemeColors(ThemeDefinition theme)
        {
            // Apply colors to application resources by replacing entire brush instances
            var resources = System.Windows.Application.Current.Resources;

            // Instead of modifying the Color property, create new brushes and replace them
            resources["BackgroundBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Background));
            resources["SidebarBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Sidebar));
            resources["ForegroundBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Foreground));
            resources["BorderBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Border));
            resources["SelectionBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Selection));
            resources["HoverBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Hover));
            resources["TextSecondaryBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.TextSecondary));
            resources["TextTertiaryBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.TextTertiary));
            resources["PrimaryBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Primary));
            resources["PrimaryHoverBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.PrimaryHover));
            resources["DangerBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Danger));
            resources["SuccessBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Success));
            resources["WarningBrush"] = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(theme.Warning));
        }

        public string[] GetAvailableThemes()
        {
            try
            {
                var files = Directory.GetFiles(ThemesDirectory, "*.json");
                var themes = new string[files.Length];
                for (int i = 0; i < files.Length; i++)
                {
                    themes[i] = Path.GetFileNameWithoutExtension(files[i]);
                }
                return themes;
            }
            catch
            {
                return new[] { "Dark", "Light" };
            }
        }

        /// <summary>
        /// Save a theme to disk. If the theme name matches an existing file, it will be overwritten.
        /// </summary>
        public bool SaveTheme(ThemeDefinition theme)
        {
            try
            {
                var path = Path.Combine(ThemesDirectory, $"{theme.Name}.json");
                var json = JsonSerializer.Serialize(theme, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(path, json);
                LogService.Instance.Info($"Theme saved: {theme.Name}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to save theme {theme.Name}", ex);
                return false;
            }
        }

        /// <summary>
        /// Delete a theme file. Returns false if file doesn't exist or deletion fails.
        /// Built-in themes (Dark, Light) should be protected by the caller.
        /// </summary>
        public bool DeleteTheme(string themeName)
        {
            try
            {
                var path = Path.Combine(ThemesDirectory, $"{themeName}.json");
                if (File.Exists(path))
                {
                    File.Delete(path);
                    LogService.Instance.Info($"Theme deleted: {themeName}");
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to delete theme {themeName}", ex);
                return false;
            }
        }

        /// <summary>
        /// Fill missing color properties with defaults from the Dark theme.
        /// This ensures themes work even if they're missing some color definitions.
        /// </summary>
        public static ThemeDefinition FillMissingColors(ThemeDefinition theme)
        {
            var defaults = new ThemeDefinition
            {
                Name = "Dark",
                Description = "Dark theme with Catppuccin colors",
                Background = "#1E1E2E",
                Sidebar = "#181825",
                Foreground = "#CDD6F4",
                Border = "#45475A",
                Selection = "#313244",
                Hover = "#2A2A3D",
                TextSecondary = "#A6ADC8",
                TextTertiary = "#585B70",
                Primary = "#89B4FA",
                PrimaryHover = "#B4BEFE",
                Danger = "#F38BA8",
                Success = "#A6E3A1",
                Warning = "#F9E2AF"
            };

            // Fill in any missing/empty properties with defaults
            if (string.IsNullOrWhiteSpace(theme.Background)) theme.Background = defaults.Background;
            if (string.IsNullOrWhiteSpace(theme.Sidebar)) theme.Sidebar = defaults.Sidebar;
            if (string.IsNullOrWhiteSpace(theme.Foreground)) theme.Foreground = defaults.Foreground;
            if (string.IsNullOrWhiteSpace(theme.Border)) theme.Border = defaults.Border;
            if (string.IsNullOrWhiteSpace(theme.Selection)) theme.Selection = defaults.Selection;
            if (string.IsNullOrWhiteSpace(theme.Hover)) theme.Hover = defaults.Hover;
            if (string.IsNullOrWhiteSpace(theme.TextSecondary)) theme.TextSecondary = defaults.TextSecondary;
            if (string.IsNullOrWhiteSpace(theme.TextTertiary)) theme.TextTertiary = defaults.TextTertiary;
            if (string.IsNullOrWhiteSpace(theme.Primary)) theme.Primary = defaults.Primary;
            if (string.IsNullOrWhiteSpace(theme.PrimaryHover)) theme.PrimaryHover = defaults.PrimaryHover;
            if (string.IsNullOrWhiteSpace(theme.Danger)) theme.Danger = defaults.Danger;
            if (string.IsNullOrWhiteSpace(theme.Success)) theme.Success = defaults.Success;
            if (string.IsNullOrWhiteSpace(theme.Warning)) theme.Warning = defaults.Warning;

            return theme;
        }
    }
}
