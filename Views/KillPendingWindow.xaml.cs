using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace customVPN.Views
{
    public partial class KillPendingWindow : Window
    {
        private readonly int _seconds;
        private CancellationTokenSource _cts = new CancellationTokenSource();

        public KillPendingWindow(int seconds)
        {
            InitializeComponent();
            _seconds = Math.Max(0, seconds);
            Loaded += KillPendingWindow_Loaded;
        }

        private async void KillPendingWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            try
            {
                for (int i = _seconds; i >= 0; i--)
                {
                    CountdownText.Text = $"Killing in {i} second{(i == 1 ? "" : "s") }...";
                    await Task.Delay(1000, _cts.Token);
                }

                // time elapsed -> Close with DialogResult true so caller continues
                DialogResult = true;
                Close();
            }
            catch (OperationCanceledException)
            {
                DialogResult = false;
                Close();
            }
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            _cts.Cancel();
        }
    }
}
