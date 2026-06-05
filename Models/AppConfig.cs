namespace ToDoolio.Models
{
    public class AppConfig
    {
        // Time of day to prompt user to add tasks for next day (24h format, e.g. "20:00")
        public string PlanningPromptTime { get; set; } = "16:00";

        // Time of day to show today's tasks when the app opens (24h format, e.g. "08:00")
        public string MorningReminderTime { get; set; } = "08:00";

        // Path where task data is stored; defaults to AppData
        public string DataDirectory { get; set; } = string.Empty;

        // Log level: Debug, Info, Warning, Error, None
        public string LogLevel { get; set; } = "Info";

        // Minimize to system tray instead of closing
        public bool MinimizeToTray { get; set; } = true;

        // Start with Windows
        public bool StartWithWindows { get; set; } = false;

        // Time-tracking rounding interval in minutes (e.g. 15 rounds 16 min → 30 min)
        public int TimeRoundingIntervalMinutes { get; set; } = 15;

        // Theme: Dark or Light
        public string Theme { get; set; } = "Dark";
    }
}
