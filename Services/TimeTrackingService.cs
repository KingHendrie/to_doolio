using System;
using ToDoolio.Models;

namespace ToDoolio.Services
{
    public class TimeTrackingService
    {
        private int _intervalMinutes;

        // Currently running session
        public Guid? ActiveTaskId { get; private set; }
        public DateOnly? ActiveTaskDate { get; private set; }
        public DateTime? SessionStart { get; private set; }

        public event Action? ActiveTaskChanged;

        public TimeTrackingService(int intervalMinutes)
        {
            _intervalMinutes = intervalMinutes;
        }

        public void UpdateInterval(int intervalMinutes) => _intervalMinutes = intervalMinutes;

        public bool IsTracking(Guid taskId) => ActiveTaskId == taskId;

        public void Start(Guid taskId, DateOnly date)
        {
            if (ActiveTaskId == taskId) return;

            // Stop any current session without saving — caller is responsible for persisting
            if (ActiveTaskId.HasValue)
                LogService.Instance.Warning($"Starting new tracking session while {ActiveTaskId} was active; previous session discarded");

            ActiveTaskId = taskId;
            ActiveTaskDate = date;
            SessionStart = DateTime.Now;
            LogService.Instance.Info($"Time tracking started for task {taskId}");
            ActiveTaskChanged?.Invoke();
        }

        /// <summary>
        /// Stops the active session and returns a completed TimeEntry with rounding applied.
        /// Returns null if nothing was running.
        /// </summary>
        public TimeEntry? Stop()
        {
            if (ActiveTaskId == null || SessionStart == null) return null;

            var stopped = DateTime.Now;
            var elapsed = (stopped - SessionStart.Value).TotalMinutes;

            var entry = new TimeEntry
            {
                StartedAt = SessionStart.Value,
                StoppedAt = stopped,
                ExactMinutes = (int)Math.Ceiling(elapsed)
            };

            LogService.Instance.Info($"Time tracking stopped for task {ActiveTaskId} — exact={entry.EffectiveExactMinutes}m");

            ActiveTaskId = null;
            ActiveTaskDate = null;
            SessionStart = null;
            ActiveTaskChanged?.Invoke();

            return entry;
        }

        public TimeSpan? CurrentElapsed =>
            SessionStart.HasValue ? DateTime.Now - SessionStart.Value : null;

        public static int RoundUp(int exactMinutes, int interval)
        {
            if (interval <= 0) return exactMinutes;
            return (int)(Math.Ceiling((double)exactMinutes / interval) * interval);
        }
    }
}
