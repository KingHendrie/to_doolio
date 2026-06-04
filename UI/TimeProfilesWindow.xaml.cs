using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using ToDoolio.Models;
using ToDoolio.Services;

namespace ToDoolio.UI
{
    public partial class TimeProfilesWindow : Window
    {
        private readonly TimeProjectStore _store;
        private TimeProject? _editing;

        public TimeProfilesWindow(TimeProjectStore store)
        {
            InitializeComponent();
            _store = store;
            ReloadProjects();
            SetEditPanelEnabled(false);
        }

        // ── Project list ─────────────────────────────────────────────────────

        private void ReloadProjects()
        {
            ProjectList.ItemsSource = null;
            ProjectList.ItemsSource = _store.GetAll();
        }

        private void ProjectList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProjectList.SelectedItem is not TimeProject p)
            {
                SetEditPanelEnabled(false);
                return;
            }

            _editing = p;
            EditHeader.Text = p.Name;
            ProjectNameBox.Text = p.Name;
            SetColour(p.Colour);
            RefreshCategoryList(p.Categories);
            SetEditPanelEnabled(true);
        }

        private void NewProject_Click(object sender, RoutedEventArgs e)
        {
            var proj = new TimeProject { Name = "New Project", Colour = PickFreshColour() };
            _store.Add(proj);
            ReloadProjects();

            // Select the new entry
            var items = (List<TimeProject>)ProjectList.ItemsSource;
            ProjectList.SelectedItem = items.Find(p => p.Id == proj.Id);
        }

        private void DeleteProject_Click(object sender, RoutedEventArgs e)
        {
            if (_editing == null) return;
            var dlg = new ConfirmDialog("Delete Project",
                $"Delete \"{_editing.Name}\" and all its categories? This cannot be undone.") { Owner = this };
            if (dlg.ShowDialog() != true) return;

            _store.Delete(_editing.Id);
            _editing = null;
            ReloadProjects();
            SetEditPanelEnabled(false);
        }

        // ── Edit panel ───────────────────────────────────────────────────────

        private void SaveProject_Click(object sender, RoutedEventArgs e)
        {
            if (_editing == null) return;
            if (string.IsNullOrWhiteSpace(ProjectNameBox.Text))
            {
                MessageBox.Show("Project name is required.", "Validation",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _editing.Name = ProjectNameBox.Text.Trim();
            _editing.Colour = _currentColour;
            _store.Update(_editing);

            EditHeader.Text = _editing.Name;
            ReloadProjects();

            // Re-select same project so list stays focused
            var items = (List<TimeProject>)ProjectList.ItemsSource;
            ProjectList.SelectedItem = items.Find(p => p.Id == _editing.Id);
        }

        // ── Categories ───────────────────────────────────────────────────────

        private void RefreshCategoryList(List<TimeCategory> cats)
        {
            CategoryList.ItemsSource = null;
            CategoryList.ItemsSource = cats;
        }

        private void AddCategory_Click(object sender, RoutedEventArgs e)
        {
            if (_editing == null) return;
            var name = NewCategoryBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;

            _editing.Categories.Add(new TimeCategory { Name = name });
            _store.Update(_editing);
            NewCategoryBox.Text = string.Empty;
            RefreshCategoryList(_editing.Categories);
        }

        private void RemoveCategory_Click(object sender, RoutedEventArgs e)
        {
            if (_editing == null) return;
            if ((sender as System.Windows.Controls.Button)?.Tag is not TimeCategory cat) return;

            _editing.Categories.RemoveAll(c => c.Id == cat.Id);
            _store.Update(_editing);
            RefreshCategoryList(_editing.Categories);
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private static readonly Random _rng = new();

        private string PickFreshColour()
        {
            var used = _store.GetAll().Select(p => p.Colour.ToUpperInvariant()).ToHashSet();

            // Try up to 20 random colours; pick the first one not already in use
            for (var i = 0; i < 20; i++)
            {
                // Keep saturation and lightness in ranges that produce vivid, readable colours
                var h = _rng.NextDouble();
                var s = 0.55 + _rng.NextDouble() * 0.35;   // 55–90%
                var l = 0.55 + _rng.NextDouble() * 0.20;   // 55–75%
                var hex = HslToHex(h, s, l);
                if (!used.Contains(hex.ToUpperInvariant()))
                    return hex;
            }

            // Fallback: just return the random colour even if it clashes
            return HslToHex(_rng.NextDouble(), 0.70, 0.65);
        }

        private static string HslToHex(double h, double s, double l)
        {
            double r, g, b;
            if (s == 0)
            {
                r = g = b = l;
            }
            else
            {
                double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
                double p = 2 * l - q;
                r = Hue2Rgb(p, q, h + 1.0 / 3);
                g = Hue2Rgb(p, q, h);
                b = Hue2Rgb(p, q, h - 1.0 / 3);
            }
            return $"#{(int)(r * 255):X2}{(int)(g * 255):X2}{(int)(b * 255):X2}";
        }

        private static double Hue2Rgb(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6) return p + (q - p) * 6 * t;
            if (t < 0.5) return q;
            if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
            return p;
        }

        private string _currentColour = "#89B4FA";

        private void ColourPreview_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var picker = new ColourPickerWindow(_currentColour) { Owner = this };
            if (picker.ShowDialog() != true) return;
            SetColour(picker.SelectedHex);
        }

        private void SetColour(string hex)
        {
            _currentColour = hex;
            ColourHexLabel.Text = hex;
            try
            {
                var c = (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(hex);
                ColourPreview.Background = new System.Windows.Media.SolidColorBrush(c);
            }
            catch { }
        }

        private void SetEditPanelEnabled(bool enabled)
        {
            ProjectNameBox.IsEnabled = enabled;
            NewCategoryBox.IsEnabled = enabled;
            if (!enabled)
            {
                EditHeader.Text = "Select a project";
                ProjectNameBox.Text = string.Empty;
                SetColour("#89B4FA");
                CategoryList.ItemsSource = null;
            }
        }
    }
}
