using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using customVPN.Helpers;
using customVPN.Models;
using customVPN.Services;

namespace customVPN.ViewModels
{
    public class AppProtectionViewModel : BaseViewModel
    {
        private readonly IFirewallRuleManager _firewall;
        private readonly IAdapterDetector _adapterDetector;
        private readonly IConfigManager _configManager;

        public ObservableCollection<ProtectedAppModel> Apps { get; } = new ObservableCollection<ProtectedAppModel>();

        public ICommand AddProtectionCommand { get; }
        public ICommand RemoveProtectionCommand { get; }
        public ICommand SaveProtectedAppsCommand { get; }

        public AppProtectionViewModel(IFirewallRuleManager firewall, IAdapterDetector adapterDetector, IConfigManager configManager)
        {
            _firewall = firewall;
            _adapterDetector = adapterDetector;
            _configManager = configManager;

            AddProtectionCommand = new RelayCommand(async obj =>
            {
                if (obj is ProtectedAppModel app)
                {
                    var adapter = await _adapterDetector.FindVpnAdapterAliasAsync();
                    if (adapter != null)
                    {
                        await _firewall.ApplyProtectionRulesAsync(app.ExecutablePath, adapter);
                        app.IsProtected = true;
                    }
                }
            });

            RemoveProtectionCommand = new RelayCommand(async obj =>
            {
                if (obj is ProtectedAppModel app)
                {
                    await _firewall.RemoveProtectionRulesAsync(app.ExecutablePath);
                    app.IsProtected = false;
                }
            });

            SaveProtectedAppsCommand = new RelayCommand(async _ => await SaveProtectedAppsAsync());

            _ = LoadProtectedAppsAsync();
        }

        private async Task LoadProtectedAppsAsync()
        {
            var settings = await _configManager.LoadSettingsAsync();
            Apps.Clear();
            foreach (var a in settings.ProtectedApps)
            {
                Apps.Add(a);
            }
        }

        private async Task SaveProtectedAppsAsync()
        {
            var settings = await _configManager.LoadSettingsAsync();
            settings.ProtectedApps = new System.Collections.Generic.List<ProtectedAppModel>(Apps);
            await _configManager.SaveSettingsAsync(settings);
        }
    }
}
