namespace ToDoolio.Models
{
    public class ThemeDefinition
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        // Main colors
        public string Background { get; set; } = "#1E1E2E";
        public string Sidebar { get; set; } = "#181825";
        public string Foreground { get; set; } = "#CDD6F4";
        public string Border { get; set; } = "#45475A";
        public string Selection { get; set; } = "#313244";
        public string Hover { get; set; } = "#2A2A3D";
        public string TextSecondary { get; set; } = "#A6ADC8";
        public string TextTertiary { get; set; } = "#585B70";

        // Accent colors
        public string Primary { get; set; } = "#89B4FA";
        public string PrimaryHover { get; set; } = "#B4BEFE";
        public string Danger { get; set; } = "#F38BA8";
        public string Success { get; set; } = "#A6E3A1";
        public string Warning { get; set; } = "#F9E2AF";
    }
}
