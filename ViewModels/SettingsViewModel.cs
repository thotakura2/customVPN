using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Win32;
using customVPN.Helpers;
using customVPN.Models;
using customVPN.Services;

namespace customVPN.ViewModels
{
    public class SettingsViewModel : BaseViewModel
    {
        private readonly IConfigManager _configManager;

        private string _openVpnExePath = @"C:\Program Files\OpenVPN\bin\openvpn.exe";
        public string OpenVpnExePath { get => _openVpnExePath; set => SetProperty(ref _openVpnExePath, value); }

        private string _preferredStopSignal = "SIGTERM";
        public string PreferredStopSignal { get => _preferredStopSignal; set => SetProperty(ref _preferredStopSignal, value); }

        private bool _confirmBeforeForceKill = true;
        public bool ConfirmBeforeForceKill { get => _confirmBeforeForceKill; set => SetProperty(ref _confirmBeforeForceKill, value); }

        public ICommand BrowseOpenVpnExeCommand { get; }
        public ICommand SaveSettingsCommand { get; }

        public SettingsViewModel(IConfigManager configManager)
        {
            _configManager = configManager;
            BrowseOpenVpnExeCommand = new RelayCommand(_ => BrowseExecutable());
            SaveSettingsCommand = new RelayCommand(async _ => await SaveAsync());

            _ = LoadAsync();
        }

        private void BrowseExecutable()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Executable Files (*.exe)|*.exe",
                Multiselect = false
            };

            if (dlg.ShowDialog() == true)
            {
                OpenVpnExePath = dlg.FileName;
            }
        }

        private async Task LoadAsync()
        {
            var s = await _configManager.LoadSettingsAsync();
            OpenVpnExePath = s.OpenVpnExePath;
            PreferredStopSignal = string.IsNullOrEmpty(s.PreferredStopSignal) ? "SIGTERM" : s.PreferredStopSignal;
            ConfirmBeforeForceKill = s.ConfirmBeforeForceKill;
        }

        private async Task SaveAsync()
        {
            var s = new SettingsModel { OpenVpnExePath = OpenVpnExePath, PreferredStopSignal = PreferredStopSignal, ConfirmBeforeForceKill = ConfirmBeforeForceKill };
            await _configManager.SaveSettingsAsync(s);
        }
    }
}
