using System;
using System.Diagnostics;
using System.Windows;
using ToDoolio.Services;

namespace ToDoolio.UI
{
    public partial class ProfileWindow : Window
    {
        private readonly ConfigService _configService;
        private readonly ThemeService _themeService;
        private string _previousTheme;

        public ProfileWindow(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService;
            _themeService = new ThemeService();
            _previousTheme = _configService.Current.Theme;

            // Populate available themes
            var availableThemes = _themeService.GetAvailableThemes();
            foreach (var theme in availableThemes)
            {
                ThemeComboBox.Items.Add(theme);
            }

            // Set current theme
            ThemeComboBox.SelectedItem = _previousTheme;
        }

        private void ThemeComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (ThemeComboBox.SelectedItem is not string selectedTheme || selectedTheme == _previousTheme)
                return;

            // Save the new theme
            _configService.Current.Theme = selectedTheme;
            _configService.Save();

            // Restart the application
            RestartApplication();
        }

        private void CreateTheme_Click(object sender, RoutedEventArgs e)
        {
            var window = new CustomThemeWindow(_themeService);
            if (window.ShowDialog() == true)
            {
                // Refresh the combo box
                RefreshThemeList();
            }
        }

        private void EditTheme_Click(object sender, RoutedEventArgs e)
        {
            if (ThemeComboBox.SelectedItem is not string themeName)
            {
                MessageBox.Show("Please select a theme to edit.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var theme = _themeService.LoadTheme(themeName);
            if (theme == null)
            {
                MessageBox.Show($"Failed to load theme '{themeName}'.", "Load Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var window = new CustomThemeWindow(_themeService, theme);
            if (window.ShowDialog() == true)
            {
                // Refresh the combo box
                RefreshThemeList();
            }
        }

        private void DeleteTheme_Click(object sender, RoutedEventArgs e)
        {
            if (ThemeComboBox.SelectedItem is not string themeName)
            {
                MessageBox.Show("Please select a theme to delete.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Prevent deletion of built-in themes
            if (themeName == "Dark" || themeName == "Light")
            {
                MessageBox.Show("Built-in themes cannot be deleted.", "Delete Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Are you sure you want to delete the '{themeName}' theme?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes)
                return;

            if (_themeService.DeleteTheme(themeName))
            {
                RefreshThemeList();
            }
            else
            {
                MessageBox.Show($"Failed to delete theme '{themeName}'.", "Delete Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshThemeList()
        {
            var currentSelection = ThemeComboBox.SelectedItem?.ToString();
            ThemeComboBox.Items.Clear();

            var availableThemes = _themeService.GetAvailableThemes();
            foreach (var theme in availableThemes)
            {
                ThemeComboBox.Items.Add(theme);
            }

            // Restore selection if it still exists
            if (currentSelection != null && ThemeComboBox.Items.Contains(currentSelection))
            {
                ThemeComboBox.SelectedItem = currentSelection;
            }
            else if (ThemeComboBox.Items.Count > 0)
            {
                ThemeComboBox.SelectedIndex = 0;
            }
        }

        private void RestartApplication()
        {
            // Close this window first
            Close();

            // Close the main window to trigger application restart
            System.Windows.Application.Current.MainWindow?.Close();

            // Restart the application
            System.Diagnostics.Process.Start(System.Diagnostics.Process.GetCurrentProcess().MainModule!.FileName);
            System.Windows.Application.Current.Shutdown();
        }

        private void OpenConfig_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo(_configService.ConfigPath) { UseShellExecute = true });
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
