using System.Windows;

namespace ToDoolio.UI
{
    public partial class ConfirmDialog : Window
    {
        public ConfirmDialog(string title, string message, string confirmLabel = "Delete")
        {
            InitializeComponent();
            TitleText.Text = title;
            MessageText.Text = message;
            ConfirmBtn.Content = confirmLabel;
        }

        private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
