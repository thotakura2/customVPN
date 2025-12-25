using System.Windows.Input;
using customVPN.Helpers;
using customVPN.Services;

namespace customVPN.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        public DashboardViewModel Dashboard { get; }
        public LogsViewModel Logs { get; }
        public AppProtectionViewModel AppProtection { get; }
        public SettingsViewModel Settings { get; }

        private object _selectedView = null!;
        public object SelectedView
        {
            get => _selectedView;
            set => SetProperty(ref _selectedView, value);
        }

        public ICommand ShowDashboardCommand { get; }
        public ICommand ShowLogsCommand { get; }
        public ICommand ShowAppProtectionCommand { get; }
        public ICommand ShowSettingsCommand { get; }
        public ICommand ToggleThemeCommand { get; }

        public MainWindowViewModel(
            DashboardViewModel dashboard,
            LogsViewModel logs,
            AppProtectionViewModel appProtection,
            SettingsViewModel settings)
        {
            Dashboard = dashboard;
            Logs = logs;
            AppProtection = appProtection;
            Settings = settings;

            SelectedView = Dashboard;

            ShowDashboardCommand = new RelayCommand(_ => SelectedView = Dashboard);
            ShowLogsCommand = new RelayCommand(_ => SelectedView = Logs);
            ShowAppProtectionCommand = new RelayCommand(_ => SelectedView = AppProtection);
            ShowSettingsCommand = new RelayCommand(_ => SelectedView = Settings);

            ToggleThemeCommand = new RelayCommand(_ => { /* theme toggling handled in View / App resources */ });
        }
    }
}
