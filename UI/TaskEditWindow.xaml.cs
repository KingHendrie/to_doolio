using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ToDoolio.Models;
using ToDoolio.Services;

namespace ToDoolio.UI
{
    public partial class TaskEditWindow : Window
    {
        public TaskItem? Result { get; private set; }
        private readonly TaskItem? _existing;
        private readonly List<TimeProject> _projects;

        public TaskEditWindow(TaskItem? existing, DateOnly defaultDate, TimeProjectStore projectStore)
        {
            InitializeComponent();
            _existing = existing;
            _projects = projectStore.GetAll();

            PopulateProjectCombo();

            if (existing != null)
            {
                WindowTitle.Text = "Edit Task";
                TitleBox.Text = existing.Title;
                DescBox.Text = existing.Description;
                DatePicker.SelectedDate = existing.ScheduledDate.ToDateTime(TimeOnly.MinValue);

                TrackTimeCheck.IsChecked = existing.IsTimeTracked;
                ProfilePanel.Visibility = existing.IsTimeTracked ? Visibility.Visible : Visibility.Collapsed;

                if (existing.TimeProjectId.HasValue)
                {
                    var proj = _projects.FirstOrDefault(p => p.Id == existing.TimeProjectId.Value);
                    if (proj != null)
                    {
                        ProjectCombo.SelectedValue = proj.Id;
                        PopulateCategoryCombo(proj, existing.TimeCategoryId);
                    }
                }
            }
            else
            {
                WindowTitle.Text = "Add Task";
                DatePicker.SelectedDate = defaultDate.ToDateTime(TimeOnly.MinValue);
            }
        }

        private void PopulateProjectCombo()
        {
            var items = new List<ComboItem> { new(null, "(none)") };
            items.AddRange(_projects.Select(p => new ComboItem(p.Id, p.Name)));
            ProjectCombo.ItemsSource = items;
            ProjectCombo.DisplayMemberPath = nameof(ComboItem.Label);
            ProjectCombo.SelectedValuePath = nameof(ComboItem.Value);
            ProjectCombo.SelectedIndex = 0;
        }

        private void PopulateCategoryCombo(TimeProject project, Guid? selectedCategoryId)
        {
            var items = new List<ComboItem> { new(null, "(none)") };
            items.AddRange(project.Categories.Select(c => new ComboItem(c.Id, c.Name)));
            CategoryCombo.ItemsSource = items;
            CategoryCombo.DisplayMemberPath = nameof(ComboItem.Label);
            CategoryCombo.SelectedValuePath = nameof(ComboItem.Value);

            CategoryCombo.SelectedValue = selectedCategoryId;
            if (CategoryCombo.SelectedIndex < 0) CategoryCombo.SelectedIndex = 0;

            CategoryPanel.Visibility = project.Categories.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private sealed record ComboItem(Guid? Value, string Label);

        private void TrackTime_Changed(object sender, RoutedEventArgs e)
        {
            ProfilePanel.Visibility = TrackTimeCheck.IsChecked == true
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ProjectCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedId = ProjectCombo.SelectedValue as Guid?;
            if (selectedId == null)
            {
                CategoryPanel.Visibility = Visibility.Collapsed;
                return;
            }

            var proj = _projects.FirstOrDefault(p => p.Id == selectedId.Value);
            if (proj == null) return;
            PopulateCategoryCombo(proj, null);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleBox.Text))
            {
                MessageBox.Show("Title is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var date = DatePicker.SelectedDate.HasValue
                ? DateOnly.FromDateTime(DatePicker.SelectedDate.Value)
                : DateOnly.FromDateTime(DateTime.Today);

            var isTracked = TrackTimeCheck.IsChecked == true;
            var projectId = isTracked ? ProjectCombo.SelectedValue as Guid? : null;
            var categoryId = isTracked ? CategoryCombo.SelectedValue as Guid? : null;

            if (_existing != null)
            {
                _existing.Title = TitleBox.Text.Trim();
                _existing.Description = DescBox.Text.Trim();
                _existing.ScheduledDate = date;
                _existing.IsTimeTracked = isTracked;
                _existing.TimeProjectId = projectId;
                _existing.TimeCategoryId = categoryId;
                Result = _existing;
            }
            else
            {
                Result = new TaskItem
                {
                    Title = TitleBox.Text.Trim(),
                    Description = DescBox.Text.Trim(),
                    ScheduledDate = date,
                    IsTimeTracked = isTracked,
                    TimeProjectId = projectId,
                    TimeCategoryId = categoryId
                };
            }

            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
