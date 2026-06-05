using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Threading;
using ToDoolio.Models;
using ToDoolio.Services;

namespace ToDoolio.UI
{
    public partial class MainWindow : Window
    {
        private readonly ConfigService _configService;
        private TaskStore _store;
        private TimeProjectStore _projectStore;
        private readonly SchedulerService _scheduler;
        private readonly TimeTrackingService _timeTracker;
        private DateOnly _currentDate;
        private NotifyIcon? _trayIcon;
        private bool _forceClose;

        // Ticks elapsed display while a session is running
        private readonly DispatcherTimer _elapsedTimer;
        private string _baseStatsText = string.Empty;

        private enum TaskFilter { All, Active, Completed }
        private TaskFilter _filter = TaskFilter.All;
        private readonly HashSet<Guid> _expandedFeedback = new();

        public MainWindow()
        {
            InitializeComponent();

            _configService = new ConfigService();
            LogService.Instance.Debug($"Data directory: {GetDataDir()}");
            _store = new TaskStore(GetDataDir());
            _projectStore = new TimeProjectStore(GetDataDir());
            _scheduler = new SchedulerService(_configService.Current);
            _timeTracker = new TimeTrackingService(_configService.Current.TimeRoundingIntervalMinutes);

            _configService.ConfigChanged += OnConfigChanged;
            _scheduler.PlanningTimeReached += OnPlanningTime;
            _scheduler.MorningReminderReached += OnMorningReminder;
            _timeTracker.ActiveTaskChanged += () => Dispatcher.Invoke(RefreshTaskList);

            _currentDate = DateOnly.FromDateTime(DateTime.Today);

            _elapsedTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _elapsedTimer.Tick += (_, _) => RefreshElapsedBadge();

            SetupTray();
            _scheduler.Start();
            RefreshTaskList();
        }

        private string GetDataDir()
        {
            var dir = _configService.Current.DataDirectory;
            if (string.IsNullOrEmpty(dir))
                dir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ToDoolio");
            return dir;
        }

        private void OnConfigChanged(AppConfig cfg)
        {
            LogService.Instance.Info("Config change applied to MainWindow");
            _scheduler.UpdateConfig(cfg);
            _timeTracker.UpdateInterval(cfg.TimeRoundingIntervalMinutes);
            _store = new TaskStore(GetDataDir());
            _projectStore = new TimeProjectStore(GetDataDir());
            Dispatcher.Invoke(RefreshTaskList);
        }

        private void OnPlanningTime()
        {
            Dispatcher.Invoke(() =>
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
                _currentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
                RefreshTaskList();
                var dlg = new PlanningPromptWindow(_currentDate) { Owner = this };
                if (dlg.ShowDialog() == true && dlg.NewTask != null)
                {
                    _store.AddTask(dlg.NewTask);
                    RefreshTaskList();
                }
            });
        }

        private void OnMorningReminder()
        {
            Dispatcher.Invoke(() =>
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
                _currentDate = DateOnly.FromDateTime(DateTime.Today);
                RefreshTaskList();
            });
        }

        private void RefreshTaskList()
        {
            var tasks = _store.GetForDate(_currentDate)
                             .OrderBy(t => t.IsCompleted ? 1 : 0)
                             .ToList();
            var interval = _configService.Current.TimeRoundingIntervalMinutes;
            foreach (var t in tasks)
            {
                t.IsTimerRunning = _timeTracker.IsTracking(t.Id);
                t.IsFeedbackExpanded = _expandedFeedback.Contains(t.Id);
                var exactTotal = 0;
                foreach (var e in t.TimeEntries)
                {
                    exactTotal += e.EffectiveExactMinutes;
                    e.RoundedMinutes = TimeTrackingService.RoundUp(e.EffectiveExactMinutes, interval);
                }
                var billedTotal = TimeTrackingService.RoundUp(exactTotal, interval);
                t.TimeTrackedDisplay = exactTotal > 0
                    ? (billedTotal != exactTotal
                        ? $"⏱ {FormatMinutes(billedTotal)} logged · {FormatMinutes(exactTotal)} actual"
                        : $"⏱ {FormatMinutes(exactTotal)}")
                    : string.Empty;
            }

            DateHeader.Text = _currentDate == DateOnly.FromDateTime(DateTime.Today)
                ? $"Today  —  {_currentDate:dddd, dd MMMM yyyy}"
                : $"{_currentDate:dddd, dd MMMM yyyy}";

            var done        = tasks.Count(t => t.IsCompleted);
            var exactAll    = tasks.SelectMany(t => t.TimeEntries).Sum(e => e.EffectiveExactMinutes);
            var billedAll   = TimeTrackingService.RoundUp(exactAll, interval);
            var timeStr     = exactAll > 0
                ? (billedAll != exactAll
                    ? $"  ·  {FormatMinutes(billedAll)} logged · {FormatMinutes(exactAll)} actual"
                    : $"  ·  {FormatMinutes(exactAll)} tracked")
                : string.Empty;
            _baseStatsText  = $"{tasks.Count} tasks  ·  {done} completed  ·  {tasks.Count - done} remaining{timeStr}";
            StatsText.Text  = _baseStatsText;

            var filtered = _filter switch
            {
                TaskFilter.Active    => tasks.Where(t => !t.IsCompleted).ToList(),
                TaskFilter.Completed => tasks.Where(t =>  t.IsCompleted).ToList(),
                _                    => tasks
            };

            TaskList.ItemsSource = null;
            TaskList.ItemsSource = filtered;

            UpdateFilterButtons();
            RefreshElapsedBadge();
        }

        private void RefreshElapsedBadge()
        {
            var elapsed = _timeTracker.CurrentElapsed;
            if (elapsed.HasValue && _timeTracker.ActiveTaskId.HasValue)
            {
                _elapsedTimer.Start();
                var e = elapsed.Value;
                StatsText.Text = _baseStatsText + $"  |  ▶ {e.Hours:D2}:{e.Minutes:D2}:{e.Seconds:D2} running";
            }
            else
            {
                _elapsedTimer.Stop();
                StatsText.Text = _baseStatsText;
            }
        }

        // ── Sidebar buttons ──────────────────────────────────────────────────

        private void ShowToday_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = DateOnly.FromDateTime(DateTime.Today);
            RefreshTaskList();
        }

        private void ShowTomorrow_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            RefreshTaskList();
        }

        private void ShowHistory_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new HistoryWindow(_store) { Owner = this };
            dlg.ShowDialog();
            RefreshTaskList();
        }

        private void PlanNextDay_Click(object sender, RoutedEventArgs e)
        {
            var tomorrow = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            var dlg = new PlanningPromptWindow(tomorrow) { Owner = this };
            if (dlg.ShowDialog() == true && dlg.NewTask != null)
            {
                _store.AddTask(dlg.NewTask);
                if (_currentDate == tomorrow) RefreshTaskList();
            }
        }

        private void Profile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new ProfileWindow(_configService) { Owner = this };
            dlg.ShowDialog();
        }

        private void OpenConfig_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo(_configService.ConfigPath) { UseShellExecute = true });
        }

        private void TimeProfiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new TimeProfilesWindow(_projectStore) { Owner = this };
            dlg.ShowDialog();
        }

        private void TimeSummary_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new TimeSummaryWindow(_store, _projectStore,
                _configService.Current.TimeRoundingIntervalMinutes) { Owner = this };
            dlg.ShowDialog();
        }

        private void PrevDay_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _currentDate.AddDays(-1);
            RefreshTaskList();
        }

        private void NextDay_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _currentDate.AddDays(1);
            RefreshTaskList();
        }

        // ── Task actions ─────────────────────────────────────────────────────

        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new TaskEditWindow(null, _currentDate, _projectStore) { Owner = this };
            if (dlg.ShowDialog() == true && dlg.Result != null)
            {
                _store.AddTask(dlg.Result);
                RefreshTaskList();
            }
        }

        private void EditTask_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as System.Windows.Controls.Button)?.Tag is not TaskItem task) return;
            var dlg = new TaskEditWindow(task, _currentDate, _projectStore) { Owner = this };
            if (dlg.ShowDialog() == true && dlg.Result != null)
            {
                _store.UpdateTask(dlg.Result);
                RefreshTaskList();
            }
        }

        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as System.Windows.Controls.Button)?.Tag is not TaskItem task) return;
            if (task.Id == _timeTracker.ActiveTaskId)
            {
                var warn = new ConfirmDialog("Active Session",
                    "Stop time tracking before deleting this task.", "OK") { Owner = this };
                warn.ShowDialog();
                return;
            }
            var dlg = new ConfirmDialog("Delete Task",
                $"Delete \"{task.Title}\"? This cannot be undone.") { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                _store.DeleteTask(task.Id, task.ScheduledDate);
                RefreshTaskList();
            }
        }

        private void ToggleFeedback_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as System.Windows.Controls.Button)?.Tag is not TaskItem task) return;
            if (!_expandedFeedback.Remove(task.Id))
                _expandedFeedback.Add(task.Id);
            RefreshTaskList();
        }

        private void AddFeedback_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as System.Windows.Controls.Button)?.Tag is not TaskItem task) return;
            var dlg = new FeedbackWindow(task.Title) { Owner = this };
            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.FeedbackText))
            {
                _store.AddFeedback(task.Id, task.ScheduledDate, new FeedbackEntry { Text = dlg.FeedbackText });
                RefreshTaskList();
            }
        }

        private void TaskCompleted_Changed(object sender, RoutedEventArgs e)
        {
            if ((sender as System.Windows.Controls.CheckBox)?.DataContext is not TaskItem task) return;
            _store.UpdateTask(task);
            RefreshTaskList();
        }

        private void ToggleTimer_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as System.Windows.Controls.Button)?.Tag is not TaskItem task) return;

            if (_timeTracker.IsTracking(task.Id))
            {
                // Stop
                var entry = _timeTracker.Stop();
                if (entry != null)
                {
                    task.TimeEntries.Add(entry);
                    _store.UpdateTask(task);
                }
            }
            else
            {
                // Stop any currently running session first and save it
                if (_timeTracker.ActiveTaskId.HasValue && _timeTracker.ActiveTaskDate.HasValue)
                {
                    var prev = _store.GetForDate(_timeTracker.ActiveTaskDate.Value)
                                     .FirstOrDefault(t => t.Id == _timeTracker.ActiveTaskId.Value);
                    var entry = _timeTracker.Stop();
                    if (prev != null && entry != null)
                    {
                        prev.TimeEntries.Add(entry);
                        _store.UpdateTask(prev);
                    }
                }
                _timeTracker.Start(task.Id, task.ScheduledDate);
            }

            RefreshTaskList();
        }

        // ── Filter ───────────────────────────────────────────────────────────

        private void FilterAll_Click(object sender, RoutedEventArgs e)    { _filter = TaskFilter.All;       RefreshTaskList(); }
        private void FilterActive_Click(object sender, RoutedEventArgs e)  { _filter = TaskFilter.Active;    RefreshTaskList(); }
        private void FilterDone_Click(object sender, RoutedEventArgs e)    { _filter = TaskFilter.Completed; RefreshTaskList(); }

        private void UpdateFilterButtons()
        {
            SetFilterActive(FilterAllBtn,    _filter == TaskFilter.All);
            SetFilterActive(FilterActiveBtn, _filter == TaskFilter.Active);
            SetFilterActive(FilterDoneBtn,   _filter == TaskFilter.Completed);
        }

        private static void SetFilterActive(System.Windows.Controls.Button btn, bool active)
        {
            btn.Background = active
                ? new System.Windows.Media.SolidColorBrush(
                      (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString("#89B4FA"))
                : new System.Windows.Media.SolidColorBrush(
                      (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString("#313244"));
            btn.Foreground = active
                ? new System.Windows.Media.SolidColorBrush(
                      (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString("#1E1E2E"))
                : new System.Windows.Media.SolidColorBrush(
                      (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString("#A6ADC8"));
        }

        // ── Tray ─────────────────────────────────────────────────────────────

        private void SetupTray()
        {
            _trayIcon = new NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Information,
                Text = "ToDoolio",
                Visible = true
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add("Open", null, (_, _) => { Show(); Activate(); WindowState = WindowState.Normal; });
            menu.Items.Add("Today's Tasks", null, (_, _) => { Show(); ShowToday_Click(this, new RoutedEventArgs()); Activate(); WindowState = WindowState.Normal; });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, (_, _) => { _forceClose = true; System.Windows.Application.Current.Shutdown(); });
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += (_, _) => { Show(); Activate(); WindowState = WindowState.Normal; };
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_forceClose && _configService.Current.MinimizeToTray)
            {
                e.Cancel = true;
                Hide();
                LogService.Instance.Info("Window hidden to tray");
                _trayIcon?.ShowBalloonTip(1500, "ToDoolio", "Running in the background.", ToolTipIcon.Info);
            }
            else
            {
                // Auto-stop any live tracking session before exit
                if (_timeTracker.ActiveTaskId.HasValue && _timeTracker.ActiveTaskDate.HasValue)
                {
                    var prev = _store.GetForDate(_timeTracker.ActiveTaskDate.Value)
                                     .FirstOrDefault(t => t.Id == _timeTracker.ActiveTaskId.Value);
                    var entry = _timeTracker.Stop();
                    if (prev != null && entry != null)
                    {
                        prev.TimeEntries.Add(entry);
                        _store.UpdateTask(prev);
                    }
                }
                LogService.Instance.Info("Window closing — shutting down services");
                _trayIcon?.Dispose();
                _scheduler.Dispose();
                _configService.Dispose();
            }
        }

        private static string FormatMinutes(int m) =>
            m < 60 ? $"{m}m" : (m % 60 == 0 ? $"{m / 60}h" : $"{m / 60}h {m % 60}m");
    }
}
