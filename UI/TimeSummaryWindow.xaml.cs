using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ToDoolio.Models;
using ToDoolio.Services;

namespace ToDoolio.UI
{
    public partial class TimeSummaryWindow : Window
    {
        private readonly TaskStore _taskStore;
        private readonly TimeProjectStore _projectStore;
        private readonly int _roundingInterval;

        public TimeSummaryWindow(TaskStore taskStore, TimeProjectStore projectStore, int roundingInterval)
        {
            InitializeComponent();
            _taskStore = taskStore;
            _projectStore = projectStore;
            _roundingInterval = roundingInterval;

            var today = DateTime.Today;
            var dow = (int)today.DayOfWeek;
            FromDate.SelectedDate = today.AddDays(dow == 0 ? -6 : -(dow - 1));
            ToDate.SelectedDate = today;
        }

        private void DateRange_Changed(object sender, SelectionChangedEventArgs e) => Rebuild();
        private void ShowDailyCheck_Changed(object sender, RoutedEventArgs e) => Rebuild();

        private void ThisWeek_Click(object sender, RoutedEventArgs e)
        {
            var today = DateTime.Today;
            var dow = (int)today.DayOfWeek;
            FromDate.SelectedDate = today.AddDays(dow == 0 ? -6 : -(dow - 1));
            ToDate.SelectedDate = today;
        }

        private void ThisMonth_Click(object sender, RoutedEventArgs e)
        {
            var today = DateTime.Today;
            FromDate.SelectedDate = new DateTime(today.Year, today.Month, 1);
            ToDate.SelectedDate = today;
        }

        // ── Data collection ──────────────────────────────────────────────────

        private record EntryRow(DateOnly Date, TimeEntry Entry, string TaskTitle,
                                Guid? ProjectId, Guid? CategoryId);

        private void Rebuild()
        {
            if (FromDate.SelectedDate == null || ToDate.SelectedDate == null) return;
            var from = DateOnly.FromDateTime(FromDate.SelectedDate.Value);
            var to   = DateOnly.FromDateTime(ToDate.SelectedDate.Value);
            if (from > to) return;

            var projects = _projectStore.GetAll().ToDictionary(p => p.Id);
            bool showDaily = ShowDailyCheck.IsChecked == true;

            var rows = new List<EntryRow>();
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                foreach (var task in _taskStore.GetForDate(d))
                {
                    if (!task.IsTimeTracked || task.TimeEntries.Count == 0) continue;
                    foreach (var te in task.TimeEntries)
                        rows.Add(new EntryRow(d, te, task.Title, task.TimeProjectId, task.TimeCategoryId));
                }
            }

            // Grand total: sum exact minutes across all entries, then round the aggregate
            var totalExact   = rows.Sum(r => r.Entry.EffectiveExactMinutes);
            var totalBilled  = Round(totalExact);
            TotalText.Text   = $"{FmtExact(totalExact)} exact  ·  {Fmt(totalBilled)} billed";
            SummaryPanel.Children.Clear();

            if (rows.Count == 0)
            {
                SummaryPanel.Children.Add(new TextBlock
                {
                    Text = "No tracked time in this range.",
                    Foreground = Brush(0x58, 0x5B, 0x70),
                    Margin = new Thickness(0, 16, 0, 0),
                    FontSize = 13
                });
                return;
            }

            // Group by project, round per-project aggregate for billing
            var byProject = rows
                .GroupBy(r => r.ProjectId)
                .OrderByDescending(g => g.Sum(r => r.Entry.EffectiveExactMinutes));

            foreach (var projGroup in byProject)
            {
                var proj = projGroup.Key.HasValue && projects.TryGetValue(projGroup.Key.Value, out var p) ? p : null;
                var projName    = proj?.Name ?? "Unassigned";
                var projColour  = ParseColour(proj?.Colour ?? "#585B70");
                var projExact   = projGroup.Sum(r => r.Entry.EffectiveExactMinutes);
                var projBilled  = Round(projExact);
                var fraction    = totalExact > 0 ? (double)projExact / totalExact : 0;

                SummaryPanel.Children.Add(BuildProjectRow(projName, projColour, projExact, projBilled, fraction));

                var byCategory = projGroup
                    .GroupBy(r => r.CategoryId)
                    .OrderByDescending(g => g.Sum(r => r.Entry.EffectiveExactMinutes));

                foreach (var catGroup in byCategory)
                {
                    var catName = catGroup.Key.HasValue
                        ? proj?.Categories.Find(c => c.Id == catGroup.Key.Value)?.Name ?? catGroup.Key.Value.ToString()
                        : "(no category)";
                    var catExact   = catGroup.Sum(r => r.Entry.EffectiveExactMinutes);
                    var catBilled  = Round(catExact);
                    var catEntries = catGroup.ToList();

                    SummaryPanel.Children.Add(BuildCategoryRow(catName, projColour, catExact, catBilled, projExact));

                    if (showDaily)
                    {
                        foreach (var dayGroup in catEntries.GroupBy(r => r.Date).OrderBy(g => g.Key))
                        {
                            var dayExact  = dayGroup.Sum(r => r.Entry.EffectiveExactMinutes);
                            var dayBilled = Round(dayExact);
                            SummaryPanel.Children.Add(
                                BuildDayRow(dayGroup.Key, projColour, dayExact, dayBilled,
                                    dayGroup.Select(r => (r.TaskTitle, r.Entry))));
                        }
                    }
                }
            }
        }

        // ── Row builders ─────────────────────────────────────────────────────

        private static UIElement BuildProjectRow(string name, WpfColor colour,
            int exactMin, int billedMin, double fraction)
        {
            var outer = new StackPanel();

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            left.Children.Add(new Border
            {
                Width = 12, Height = 12, CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(colour),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            });
            left.Children.Add(new TextBlock
            {
                Text = name, FontWeight = FontWeights.SemiBold, FontSize = 14,
                Foreground = Brush(0xCD, 0xD6, 0xF4),
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            });
            Grid.SetColumn(left, 0);

            // Right side: exact + billed stacked
            var rightPanel = new StackPanel { HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            rightPanel.Children.Add(new TextBlock
            {
                Text = Fmt(billedMin),
                Foreground = new SolidColorBrush(colour),
                FontWeight = FontWeights.Bold, FontSize = 14,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right
            });
            if (billedMin != exactMin)
                rightPanel.Children.Add(new TextBlock
                {
                    Text = $"{FmtExact(exactMin)} actual",
                    Foreground = Brush(0x74, 0x77, 0x8B),
                    FontSize = 10,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right
                });
            Grid.SetColumn(rightPanel, 1);

            headerGrid.Children.Add(left);
            headerGrid.Children.Add(rightPanel);
            outer.Children.Add(headerGrid);

            var barGrid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            barGrid.Children.Add(new Border { Background = Brush(0x45, 0x47, 0x5A), Height = 7, CornerRadius = new CornerRadius(3) });
            var fill = new Border
            {
                Height = 7, CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(colour),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left
            };
            barGrid.SizeChanged += (_, a) => fill.Width = a.NewSize.Width * fraction;
            barGrid.Children.Add(fill);
            outer.Children.Add(barGrid);

            return new Border
            {
                Background = Brush(0x31, 0x32, 0x44),
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(0, 0, 0, 4),
                Padding = new Thickness(12, 10, 12, 10),
                Child = outer
            };
        }

        private static UIElement BuildCategoryRow(string catName, WpfColor projColour,
            int catExact, int catBilled, int projExact)
        {
            var fraction = projExact > 0 ? (double)catExact / projExact : 0;
            var fillColour = WpfColor.FromArgb(180, projColour.R, projColour.G, projColour.B);

            var outer = new StackPanel { Margin = new Thickness(24, 0, 0, 3) };

            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var label = new TextBlock
            {
                Text = catName, FontSize = 12,
                Foreground = Brush(0xA6, 0xAD, 0xC8),
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);

            var rightPanel = new StackPanel { HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            rightPanel.Children.Add(new TextBlock
            {
                Text = Fmt(catBilled), FontSize = 12,
                Foreground = new SolidColorBrush(fillColour),
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right
            });
            if (catBilled != catExact)
                rightPanel.Children.Add(new TextBlock
                {
                    Text = $"{FmtExact(catExact)} actual",
                    Foreground = Brush(0x74, 0x77, 0x8B),
                    FontSize = 10,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right
                });
            Grid.SetColumn(rightPanel, 1);

            header.Children.Add(label);
            header.Children.Add(rightPanel);
            outer.Children.Add(header);

            var barGrid = new Grid { Margin = new Thickness(0, 3, 0, 0) };
            barGrid.Children.Add(new Border { Background = Brush(0x31, 0x32, 0x44), Height = 4, CornerRadius = new CornerRadius(2) });
            var fill = new Border
            {
                Height = 4, CornerRadius = new CornerRadius(2),
                Background = new SolidColorBrush(fillColour),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left
            };
            barGrid.SizeChanged += (_, a) => fill.Width = a.NewSize.Width * fraction;
            barGrid.Children.Add(fill);
            outer.Children.Add(barGrid);

            return outer;
        }

        private static UIElement BuildDayRow(DateOnly date, WpfColor colour,
            int dayExact, int dayBilled, IEnumerable<(string title, TimeEntry entry)> entries)
        {
            var sp = new StackPanel { Margin = new Thickness(44, 2, 0, 2) };

            var header = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 1)
            };
            header.Children.Add(new TextBlock
            {
                Text = $"{date:ddd dd MMM}", Foreground = Brush(0x74, 0x77, 0x8B),
                FontSize = 11, Width = 100
            });

            var billedText = Fmt(dayBilled);
            var exactText  = dayBilled != dayExact ? $" ({FmtExact(dayExact)} actual)" : string.Empty;
            header.Children.Add(new TextBlock
            {
                Text = billedText + exactText,
                Foreground = WpfColor.FromArgb(180, colour.R, colour.G, colour.B).ToBrush(),
                FontSize = 11, FontWeight = FontWeights.SemiBold
            });
            sp.Children.Add(header);

            foreach (var (title, entry) in entries)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = $"  • {title}  {FmtExact(entry.EffectiveExactMinutes)}  ({entry.StartedAt:HH:mm}–{entry.StoppedAt:HH:mm})",
                    Foreground = Brush(0x58, 0x5B, 0x70),
                    FontSize = 10
                });
            }

            return sp;
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private int Round(int exact) => TimeTrackingService.RoundUp(exact, _roundingInterval);

        private static SolidColorBrush Brush(byte r, byte g, byte b) =>
            new(WpfColor.FromRgb(r, g, b));

        private static WpfColor ParseColour(string hex)
        {
            try { return (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(hex); }
            catch { return WpfColor.FromRgb(0x58, 0x5B, 0x70); }
        }

        private static string Fmt(int m) =>
            m < 60 ? $"{m}m" : (m % 60 == 0 ? $"{m / 60}h" : $"{m / 60}h {m % 60}m");

        // Exact: always show as "Xm" or "Xh Ym" without rounding
        private static string FmtExact(int m) => Fmt(m);
    }

    internal static class ColourExt
    {
        internal static SolidColorBrush ToBrush(this WpfColor c) => new(c);
    }
}
