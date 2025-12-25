using System.Collections.ObjectModel;
using customVPN.Services;

namespace customVPN.ViewModels
{
    public class LogsViewModel : BaseViewModel
    {
        public ObservableCollection<string> Logs { get; } = new ObservableCollection<string>();

        public LogsViewModel(IOpenVpnController openVpn)
        {
            openVpn.LogLineReceived += line =>
            {
                App.Current?.Dispatcher?.Invoke(() =>
                {
                    Logs.Add(line);
                    if (Logs.Count > 5000) Logs.RemoveAt(0);
                });
            };
        }
    }
}
