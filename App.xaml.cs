using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using customVPN.Services;
using customVPN.ViewModels;

namespace customVPN
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private IServiceProvider? _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            var main = _serviceProvider.GetRequiredService<MainWindow>();
            main.Show();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // Services
            services.AddSingleton<ILogStreamReader, LogStreamReader>();
            services.AddSingleton<IOpenVpnController, OpenVpnController>(sp =>
            {
                // inject log reader into OpenVpnController
                var lr = sp.GetRequiredService<ILogStreamReader>();
                return new OpenVpnController(lr);
            });
            services.AddSingleton<IAdapterDetector, AdapterDetector>();
            services.AddSingleton<INetworkStatsMonitor, NetworkStatsMonitor>();
            services.AddSingleton<IFirewallRuleManager, FirewallRuleManager>();
            services.AddSingleton<IConfigManager, ConfigManager>();
            services.AddSingleton<ITelemetryService, TelemetryService>();
            services.AddSingleton<INotificationService, NotificationService>();

            // ViewModels
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<DashboardViewModel>(sp =>
            {
                return new DashboardViewModel(
                    sp.GetRequiredService<IOpenVpnController>(),
                    sp.GetRequiredService<IAdapterDetector>(),
                    sp.GetRequiredService<INetworkStatsMonitor>(),
                    sp.GetRequiredService<IConfigManager>(),
                    sp.GetRequiredService<SettingsViewModel>(),
                    sp.GetRequiredService<ITelemetryService>(),
                    sp.GetRequiredService<INotificationService>());
            });
            services.AddSingleton<LogsViewModel>(sp => new LogsViewModel(sp.GetRequiredService<IOpenVpnController>()));
            services.AddSingleton<AppProtectionViewModel>(sp => new AppProtectionViewModel(sp.GetRequiredService<IFirewallRuleManager>(), sp.GetRequiredService<IAdapterDetector>(), sp.GetRequiredService<IConfigManager>()));
            services.AddSingleton<MainWindowViewModel>(sp =>
            {
                return new MainWindowViewModel(
                    sp.GetRequiredService<DashboardViewModel>(),
                    sp.GetRequiredService<LogsViewModel>(),
                    sp.GetRequiredService<AppProtectionViewModel>(),
                    sp.GetRequiredService<SettingsViewModel>());
            });

            // Views / Windows
            services.AddTransient<MainWindow>(sp =>
            {
                // Create window and assign DataContext from DI
                var vm = sp.GetRequiredService<MainWindowViewModel>();
                var window = new MainWindow();
                window.DataContext = vm;
                return window;
            });

            // Dialogs
            services.AddTransient<Views.ConfirmKillWindow>();
            services.AddTransient<Views.KillPendingWindow>();
            services.AddTransient<Views.ToastWindow>();
        }
    }
}
