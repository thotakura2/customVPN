using System.Windows;

namespace customVPN.Views
{
    public partial class ConfirmKillWindow : Window
    {
        public int SelectedDelaySeconds { get; private set; }
        public bool DontAskAgain { get; private set; }

        public ConfirmKillWindow()
        {
            InitializeComponent();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnKill(object sender, RoutedEventArgs e)
        {
            if (int.TryParse((DelayCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString(), out var secs))
            {
                SelectedDelaySeconds = secs;
            }

            DontAskAgain = DontAskCheckbox.IsChecked == true;

            DialogResult = true;
            Close();
        }
    }
}
