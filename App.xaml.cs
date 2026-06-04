using System;
using System.IO;
using System.Windows;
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

        protected override void OnExit(ExitEventArgs e)
        {
            LogService.Instance.Info("Application exiting");
            LogService.Instance.Dispose();
            base.OnExit(e);
        }
    }
}
