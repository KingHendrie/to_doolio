using System.Windows;

namespace ToDoolio.UI
{
    public partial class FeedbackWindow : Window
    {
        public string FeedbackText => FeedbackBox.Text.Trim();

        public FeedbackWindow(string taskTitle)
        {
            InitializeComponent();
            TaskLabel.Text = taskTitle;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FeedbackBox.Text))
            {
                MessageBox.Show("Please enter feedback.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
