using System;
using System.Windows;
using ToDoolio.Models;

namespace ToDoolio.UI
{
    public partial class PlanningPromptWindow : Window
    {
        public TaskItem? NewTask { get; private set; }
        private readonly DateOnly _date;

        public PlanningPromptWindow(DateOnly date)
        {
            InitializeComponent();
            _date = date;
            HeaderText.Text = $"Plan for {date:dddd, dd MMMM}";
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleBox.Text))
            {
                MessageBox.Show("Title is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            NewTask = new TaskItem
            {
                Title = TitleBox.Text.Trim(),
                Description = DescBox.Text.Trim(),
                ScheduledDate = _date
            };
            DialogResult = true;
        }

        private void Skip_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
