using System;
using System.Windows;
using System.Windows.Controls;
using ToDoolio.Models;
using ToDoolio.Services;

namespace ToDoolio.UI
{
    public partial class CustomThemeWindow : Window
    {
        private ThemeDefinition _theme;
        private readonly ThemeService _themeService;
        private readonly bool _isEditMode;

        public CustomThemeWindow(ThemeService themeService, ThemeDefinition? existingTheme = null)
        {
            InitializeComponent();
            _themeService = themeService;
            _isEditMode = existingTheme != null;

            if (_isEditMode)
            {
                _theme = existingTheme!;
                Title = "Edit Theme";
            }
            else
            {
                _theme = new ThemeDefinition { Name = string.Empty, Description = string.Empty };
            }

            LoadThemeIntoUI();
            BuildColorGrid();
        }

        private void LoadThemeIntoUI()
        {
            ThemeNameBox.Text = _theme.Name;
            DescriptionBox.Text = _theme.Description;
        }

        private void BuildColorGrid()
        {
            var colorProperties = new (string Label, string PropertyName)[]
            {
                ("Background", nameof(_theme.Background)),
                ("Sidebar", nameof(_theme.Sidebar)),
                ("Foreground", nameof(_theme.Foreground)),
                ("Border", nameof(_theme.Border)),
                ("Selection", nameof(_theme.Selection)),
                ("Hover", nameof(_theme.Hover)),
                ("Text Secondary", nameof(_theme.TextSecondary)),
                ("Text Tertiary", nameof(_theme.TextTertiary)),
                ("Primary", nameof(_theme.Primary)),
                ("Primary Hover", nameof(_theme.PrimaryHover)),
                ("Danger", nameof(_theme.Danger)),
                ("Success", nameof(_theme.Success)),
                ("Warning", nameof(_theme.Warning)),
            };

            foreach (var (label, propertyName) in colorProperties)
            {
                var colorValue = (string)_theme.GetType().GetProperty(propertyName)?.GetValue(_theme)!;

                // Create a horizontal stack panel for label and button
                var row = new StackPanel { Orientation = WpfOrientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };

                // Label
                var labelCtrl = new System.Windows.Controls.Label
                {
                    Content = label,
                    Foreground = new System.Windows.Media.SolidColorBrush((WpfColor)WpfColorConverter.ConvertFromString("#CDD6F4")),
                    FontSize = 12,
                    Padding = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = WpfVerticalAlignment.Center,
                    Width = 120,
                };
                row.Children.Add(labelCtrl);

                // Color picker button
                var button = new System.Windows.Controls.Button
                {
                    Width = 60,
                    Height = 32,
                    Margin = new Thickness(4),
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Tag = propertyName,
                    ToolTip = colorValue,
                    Background = new System.Windows.Media.SolidColorBrush((WpfColor)WpfColorConverter.ConvertFromString(colorValue)),
                };
                button.Click += ColorButton_Click;

                row.Children.Add(button);
                ColorsGrid.Children.Add(row);
            }
        }

        private void ColorButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.Button button) return;
            if (button.Tag is not string propertyName) return;

            var currentColor = (string)_theme.GetType().GetProperty(propertyName)?.GetValue(_theme)!;
            var colorPicker = new ColourPickerWindow(currentColor);

            if (colorPicker.ShowDialog() == true)
            {
                var selectedColor = colorPicker.SelectedHex;
                _theme.GetType().GetProperty(propertyName)?.SetValue(_theme, selectedColor);
                button.Background = new System.Windows.Media.SolidColorBrush((WpfColor)WpfColorConverter.ConvertFromString(selectedColor));
                button.ToolTip = selectedColor;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            _theme.Name = ThemeNameBox.Text?.Trim() ?? string.Empty;
            _theme.Description = DescriptionBox.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(_theme.Name))
            {
                MessageBox.Show("Please enter a theme name.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_themeService.SaveTheme(_theme))
            {
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Failed to save theme. Check logs for details.", "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
