using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using ToDoolio.Models;
using ToDoolio.Services;

namespace ToDoolio
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var mutex = new System.Threading.Mutex(true, "ToDoolio_SingleInstance", out bool created);
            if (!created)
            {
                MessageBox.Show("ToDoolio is already running.", "ToDoolio", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
            System.GC.KeepAlive(mutex);

            // Boot the logger using defaults before config is loaded, then let
            // ConfigService upgrade it once the real config is available.
            var defaultLogDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ToDoolio", "logs");
            var defaults = new AppConfig();
            LogService.Initialise(defaultLogDir, defaults.LogLevel);
            LogService.Instance.Info("Application starting");

            // Create brushes in code to ensure they're unfrozen and can be updated at runtime
            InitializeBrushes();

            // Apply the theme from config
            var configService = new ConfigService();
            var themeService = new ThemeService();
            themeService.ApplyTheme(configService.Current.Theme);

            DispatcherUnhandledException += (_, ex) =>
            {
                LogService.Instance.Error("Unhandled UI exception", ex.Exception);
                ex.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
            {
                if (ex.ExceptionObject is Exception exc)
                    LogService.Instance.Error("Unhandled domain exception", exc);
            };
        }

        private void InitializeBrushes()
        {
            var resources = Current.Resources;

            // Create unfrozen brushes that can be updated dynamically
            resources["BackgroundBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0x1E, 0x1E, 0x2E));
            resources["SidebarBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0x18, 0x18, 0x25));
            resources["ForegroundBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0xCD, 0xD6, 0xF4));
            resources["BorderBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0x45, 0x47, 0x5A));
            resources["SelectionBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0x31, 0x32, 0x44));
            resources["HoverBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0x2A, 0x2A, 0x3D));
            resources["TextSecondaryBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0xA6, 0xAD, 0xC8));
            resources["TextTertiaryBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0x58, 0x5B, 0x70));
            resources["PrimaryBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0x89, 0xB4, 0xFA));
            resources["PrimaryHoverBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0xB4, 0xBE, 0xFE));
            resources["DangerBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0xF3, 0x8B, 0xA8));
            resources["SuccessBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0xA6, 0xE3, 0xA1));
            resources["WarningBrush"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xFF, 0xF9, 0xE2, 0xAF));
        }

        protected override void OnExit(ExitEventArgs e)
        {
            LogService.Instance.Info("Application exiting");
            LogService.Instance.Dispose();
            base.OnExit(e);
        }
    }
}

