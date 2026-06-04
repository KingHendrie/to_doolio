using System;
using System.Threading;
using ToDoolio.Models;

namespace ToDoolio.Services
{
    public class SchedulerService : IDisposable
    {
        private System.Threading.Timer? _timer;
        private AppConfig _config;

        public event Action? PlanningTimeReached;
        public event Action? MorningReminderReached;

        private bool _planningFiredToday;
        private bool _morningFiredToday;
        private DateOnly _lastFiredDate = DateOnly.MinValue;

        public SchedulerService(AppConfig config)
        {
            _config = config;
        }

        public void UpdateConfig(AppConfig config)
        {
            _config = config;
            LogService.Instance.Info($"Scheduler config updated — planning={config.PlanningPromptTime}, morning={config.MorningReminderTime}");
        }

        public void Start()
        {
            LogService.Instance.Info($"Scheduler started — planning={_config.PlanningPromptTime}, morning={_config.MorningReminderTime}");
            _timer = new System.Threading.Timer(Tick, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
        }

        private void Tick(object? state)
        {
            var now = DateTime.Now;
            var today = DateOnly.FromDateTime(now);

            // Reset daily fired flags at midnight
            if (_lastFiredDate != today)
            {
                _planningFiredToday = false;
                _morningFiredToday = false;
                _lastFiredDate = today;
            }

            if (!_morningFiredToday && MatchesTime(now, _config.MorningReminderTime))
            {
                _morningFiredToday = true;
                LogService.Instance.Info("Morning reminder fired");
                MorningReminderReached?.Invoke();
            }

            if (!_planningFiredToday && MatchesTime(now, _config.PlanningPromptTime))
            {
                _planningFiredToday = true;
                LogService.Instance.Info("Planning prompt fired");
                PlanningTimeReached?.Invoke();
            }
        }

        private static bool MatchesTime(DateTime now, string timeStr)
        {
            if (!TimeOnly.TryParse(timeStr, out var target)) return false;
            var current = TimeOnly.FromDateTime(now);
            // Fire within a 1-minute window of the target
            return Math.Abs((current - target).TotalMinutes) < 1;
        }

        public void Dispose() => _timer?.Dispose();
    }
}
