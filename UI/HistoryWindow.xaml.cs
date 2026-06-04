using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ToDoolio.Services;

namespace ToDoolio.UI
{
    public partial class HistoryWindow : Window
    {
        private readonly TaskStore _store;

        public HistoryWindow(TaskStore store)
        {
            InitializeComponent();
            _store = store;
            LoadDates();
        }

        private void LoadDates()
        {
            var dates = _store.GetDatesWithTasks()
                .Where(d => d < DateOnly.FromDateTime(DateTime.Today))
                .Select(d => d.ToString("ddd dd MMM yyyy"))
                .ToList();
            DateList.ItemsSource = dates;
        }

        private void DateList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DateList.SelectedItem is not string selected) return;
            if (!DateOnly.TryParseExact(selected, "ddd dd MMM yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var date)) return;

            TaskDetail.ItemsSource = _store.GetForDate(date);
        }
    }
}
