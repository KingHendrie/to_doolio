using System;
using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace ToDoolio.UI
{
    public partial class ColourPickerWindow : Window
    {
        public string SelectedHex { get; private set; } = "#89B4FA";

        // Catppuccin Mocha accent palette as presets
        private static readonly string[] Presets =
        {
            "#F38BA8", // Red
            "#FAB387", // Peach
            "#F9E2AF", // Yellow
            "#A6E3A1", // Green
            "#94E2D5", // Teal
            "#89DCEB", // Sky
            "#89B4FA", // Blue
            "#B4BEFE", // Lavender
            "#CBA6F7", // Mauve
            "#F5C2E7", // Pink
            "#585B70", // Overlay1
            "#A6ADC8", // Subtext1
        };

        private bool _suppressEvents;

        public ColourPickerWindow(string initialHex)
        {
            _suppressEvents = true;
            InitializeComponent();
            BuildPresets();
            HexBox.Text = initialHex;
            ApplyHex(initialHex);  // ends with _suppressEvents = false
        }

        // ── Preset swatches ──────────────────────────────────────────────────

        private void BuildPresets()
        {
            foreach (var hex in Presets)
            {
                var btn = new Button
                {
                    Width = 28, Height = 28,
                    Margin = new Thickness(3),
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Tag = hex,
                    ToolTip = hex
                };
                btn.Template = MakeSwatchTemplate(hex);
                btn.Click += Preset_Click;
                PresetPanel.Children.Add(btn);
            }
        }

        private static ControlTemplate MakeSwatchTemplate(string hex)
        {
            var tpl = new ControlTemplate(typeof(Button));
            var factory = new FrameworkElementFactory(typeof(Border));
            factory.SetValue(Border.BackgroundProperty, new SolidColorBrush(ParseHex(hex)));
            factory.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            factory.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(0x45, 0x47, 0x5A)));
            factory.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            tpl.VisualTree = factory;
            return tpl;
        }

        private void Preset_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not string hex) return;
            _suppressEvents = true;
            HexBox.Text = hex;
            ApplyHex(hex);
            _suppressEvents = false;
        }

        // ── Slider → colour ──────────────────────────────────────────────────

        private void HSL_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_suppressEvents) return;
            var colour = HslToRgb(HueSlider.Value / 360.0, SatSlider.Value / 100.0, LitSlider.Value / 100.0);
            var hex = $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}";
            SelectedHex = hex;
            _suppressEvents = true;
            HexBox.Text = hex;
            _suppressEvents = false;
            UpdateSwatch(colour);
        }

        // ── Hex box → sliders ────────────────────────────────────────────────

        private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressEvents) return;
            var hex = HexBox.Text.Trim();
            if (!IsValidHex(hex)) return;
            ApplyHex(hex);
        }

        private void ApplyHex(string hex)
        {
            var colour = ParseHex(hex);
            SelectedHex = hex;
            RgbToHsl(colour.R, colour.G, colour.B, out double h, out double s, out double l);
            _suppressEvents = true;
            HueSlider.Value = h * 360;
            SatSlider.Value = s * 100;
            LitSlider.Value = l * 100;
            _suppressEvents = false;
            UpdateSwatch(colour);
        }

        private void UpdateSwatch(Color c) =>
            Swatch.Background = new SolidColorBrush(c);

        // ── OK / Cancel ──────────────────────────────────────────────────────

        private void OK_Click(object sender, RoutedEventArgs e)
        {
            // Commit whatever is in the hex box if it's valid
            var hex = HexBox.Text.Trim();
            if (IsValidHex(hex)) SelectedHex = hex;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        // ── Colour math helpers ──────────────────────────────────────────────

        private static Color ParseHex(string hex)
        {
            try { return (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(hex); }
            catch { return Color.FromRgb(0x89, 0xB4, 0xFA); }
        }

        private static bool IsValidHex(string hex) =>
            System.Text.RegularExpressions.Regex.IsMatch(hex, @"^#[0-9A-Fa-f]{6}$");

        private static Color HslToRgb(double h, double s, double l)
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
            return Color.FromRgb((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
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

        private static void RgbToHsl(byte rb, byte gb, byte bb, out double h, out double s, out double l)
        {
            double r = rb / 255.0, g = gb / 255.0, b = bb / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2;

            if (max == min)
            {
                h = s = 0;
                return;
            }

            double d = max - min;
            s = l > 0.5 ? d / (2 - max - min) : d / (max + min);

            if (max == r)      h = (g - b) / d + (g < b ? 6 : 0);
            else if (max == g) h = (b - r) / d + 2;
            else               h = (r - g) / d + 4;
            h /= 6;
        }
    }
}
