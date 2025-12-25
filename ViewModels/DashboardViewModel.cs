using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using customVPN.Helpers;
using customVPN.Models;
using customVPN.Services;

namespace customVPN.ViewModels
{
    public class DashboardViewModel : BaseViewModel
    {
        private readonly IOpenVpnController _openVpn;
        private readonly IAdapterDetector _adapterDetector;
        private readonly INetworkStatsMonitor _statsMonitor;
        private readonly IConfigManager _configManager;
        private readonly SettingsViewModel _settings;
        private readonly ITelemetryService _telemetry;
        private readonly INotificationService _notification;

        private bool _isConnected;
        public bool IsConnected { get => _isConnected; set => SetProperty(ref _isConnected, value); }

        private bool _isConnecting;
        public bool IsConnecting { get => _isConnecting; set => SetProperty(ref _isConnecting, value); }

        private bool _isReconnecting;
        public bool IsReconnecting { get => _isReconnecting; set => SetProperty(ref _isReconnecting, value); }

        private long _uploadBps;
        public long UploadBps { get => _uploadBps; set => SetProperty(ref _uploadBps, value); }

        private long _downloadBps;
        public long DownloadBps { get => _downloadBps; set => SetProperty(ref _downloadBps, value); }

        private string _statusMessage = string.Empty;
        public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

        public ObservableCollection<VpnConfigModel> Configs { get; } = new ObservableCollection<VpnConfigModel>();
        private VpnConfigModel? _selectedConfig;
        public VpnConfigModel? SelectedConfig { get => _selectedConfig; set { SetProperty(ref _selectedConfig, value); ((RelayCommand)StartVpnCommand).RaiseCanExecuteChanged(); } }

        public ICommand StartVpnCommand { get; }
        public ICommand StopVpnCommand { get; }
        public ICommand ImportConfigCommand { get; }
        public ICommand RefreshConfigsCommand { get; }

        public DashboardViewModel(IOpenVpnController openVpn, IAdapterDetector adapterDetector, INetworkStatsMonitor statsMonitor, IConfigManager configManager, SettingsViewModel settings, ITelemetryService telemetry, INotificationService notification)
        {
            _openVpn = openVpn;
            _adapterDetector = adapterDetector;
            _statsMonitor = statsMonitor;
            _configManager = configManager;
            _settings = settings;
            _telemetry = telemetry;
            _notification = notification;

            _openVpn.Connected += () => 
            { 
                IsConnected = true; 
                IsConnecting = false; 
                IsReconnecting = false;
                StatusMessage = "Connected"; 
                _ = _notification.ShowAsync("VPN Connected", "The VPN tunnel is established."); 
                ((RelayCommand)StopVpnCommand).RaiseCanExecuteChanged(); 
            };
            
            _openVpn.Disconnected += () => 
            { 
                IsConnected = false; 
                IsConnecting = false; 
                IsReconnecting = false;
                StatusMessage = "Disconnected"; 
                _ = _notification.ShowAsync("VPN Disconnected", "The VPN tunnel has been disconnected."); 
                ((RelayCommand)StopVpnCommand).RaiseCanExecuteChanged(); 
            };

            // react to management state changes for precise reconnect detection
            _openVpn.StateChanged += async state =>
            {
                try
                {
                    var s = state.ToUpperInvariant();
                    if (s == "RECONNECTING")
                    {
                        IsReconnecting = true;
                        IsConnecting = false;
                        StatusMessage = "Reconnecting...";
                        var actions = new[] { new ToastAction { Id = "abort", Label = "Abort reconnect" }, new ToastAction { Id = "open", Label = "Open app" } };
                        var action = await _notification.ShowAsync("VPN Reconnecting", $"State: {state}", TimeSpan.FromSeconds(8), actions);
                        if (action == "abort")
                        {
                            var cfg = await _configManager.LoadSettingsAsync();
                            var sig = string.IsNullOrEmpty(cfg.PreferredStopSignal) ? "SIGTERM" : cfg.PreferredStopSignal;
                            var graceful = await _openVpn.StopAsync(sig);
                            if (!graceful) await _openVpn.ForceKillAsync();
                            await _telemetry.LogEventAsync("vpn_reconnect_aborted", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? string.Empty }, { "signal", sig } });
                            await _notification.ShowAsync("VPN", "Reconnection aborted.");
                        }
                        else if (action == "open")
                        {
                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                var wnd = Application.Current.MainWindow;
                                if (wnd != null)
                                {
                                    if (wnd.WindowState == WindowState.Minimized) wnd.WindowState = WindowState.Normal;
                                    wnd.Activate();
                                    wnd.Topmost = true;
                                    wnd.Topmost = false;
                                    wnd.Focus();
                                }
                            });
                        }
                    }
                    else if (s == "CONNECTING")
                    {
                        IsConnecting = true;
                        IsReconnecting = false;
                        StatusMessage = "Connecting...";
                    }
                }
                catch { }
            };

            _openVpn.LogLineReceived += async line =>
            {
                try
                {
                    var lower = line.ToLowerInvariant();
                    if (lower.Contains("auth_failed") || lower.Contains("error"))
                    {
                        await _notification.ShowAsync("VPN Error", line);
                    }
                }
                catch { }
            };

            _statsMonitor.StatsUpdated += (u, d) =>
            {
                UploadBps = u;
                DownloadBps = d;
            };

            StartVpnCommand = new RelayCommand(async _ => await StartVpnAsync(), _ => SelectedConfig != null && !_openVpn.IsRunning);
            StopVpnCommand = new RelayCommand(async _ => await StopVpnAsync(), _ => _openVpn.IsRunning);
            ImportConfigCommand = new RelayCommand(async _ => await ImportConfigAsync());
            RefreshConfigsCommand = new RelayCommand(async _ => await LoadConfigsAsync());

            // initial load
            _ = LoadConfigsAsync();
        }

        private async Task LoadConfigsAsync()
        {
            Configs.Clear();
            try
            {
                var list = await _configManager.ListConfigsAsync();
                foreach (var c in list) Configs.Add(c);
                if (Configs.Count > 0 && SelectedConfig == null)
                    SelectedConfig = Configs.FirstOrDefault();
                StatusMessage = "Configs loaded.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to load configs: {ex.Message}";
            }
        }

        private async Task ImportConfigAsync()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "OpenVPN Config (*.ovpn)|*.ovpn",
                Multiselect = false
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var imported = await _configManager.ImportOvpnAsync(dlg.FileName);
                    Configs.Add(imported);
                    SelectedConfig = imported;
                    StatusMessage = $"Imported: {imported.Name}";
                }
                catch (Exception ex)
                {
                    StatusMessage = $"Import failed: {ex.Message}";
                }
            }
        }

        private async Task StartVpnAsync()
        {
            if (SelectedConfig == null)
            {
                StatusMessage = "Select a config first.";
                return;
            }

            var exe = _settings.OpenVpnExePath;
            try
            {
                StatusMessage = "Starting OpenVPN...";
                IsConnecting = true;
                await _notification.ShowAsync("VPN", "Connecting...");
                await _openVpn.StartWithManagementAsync(exe, SelectedConfig.Path);
                StatusMessage = "OpenVPN started.";
                var adapter = await _adapterDetector.FindVpnAdapterAliasAsync();
                if (adapter != null)
                {
                    _ = _statsMonitor.StartMonitoringAsync(adapter, TimeSpan.FromSeconds(1), CancellationToken.None);
                }
                else
                {
                    StatusMessage = "Started but adapter not detected yet.";
                }
            }
            catch (Exception ex)
            {
                IsConnecting = false;
                StatusMessage = $"Failed to start OpenVPN: {ex.Message}";
                await _notification.ShowAsync("VPN Error", ex.Message);
            }
        }

        private async Task StopVpnAsync()
        {
            try
            {
                StatusMessage = "Attempting graceful stop...";
                await _notification.ShowAsync("VPN", "Disconnecting...");
                // use settings to pick signal
                var settings = await _configManager.LoadSettingsAsync();
                var sig = string.IsNullOrEmpty(settings.PreferredStopSignal) ? "SIGTERM" : settings.PreferredStopSignal;

                var graceful = await _openVpn.StopAsync(sig);
                if (graceful)
                {
                    StatusMessage = "OpenVPN stopped gracefully.";
                    await _statsMonitor.StopAsync();
                    await _notification.ShowAsync("VPN Disconnected", "VPN stopped gracefully.");
                    return;
                }

                // prompt user for force kill using confirm dialog
                var confirm = true;
                var settingsConfirm = await _configManager.LoadSettingsAsync();
                if (settingsConfirm != null) confirm = settingsConfirm.ConfirmBeforeForceKill;

                if (confirm)
                {
                    // show ConfirmKillWindow on UI thread
                    ConfirmKillWindowResult? result = null;
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        var dlg = new customVPN.Views.ConfirmKillWindow();
                        dlg.Owner = Application.Current.MainWindow;
                        var ok = dlg.ShowDialog();
                        if (ok == true)
                        {
                            result = new ConfirmKillWindowResult { DelaySeconds = dlg.SelectedDelaySeconds, DontAskAgain = dlg.DontAskAgain };
                        }
                    });

                    if (result != null)
                    {
                        if (result.DontAskAgain)
                        {
                            var s = await _configManager.LoadSettingsAsync();
                            s.ConfirmBeforeForceKill = false;
                            await _configManager.SaveSettingsAsync(s);
                        }

                        if (result.DelaySeconds > 0)
                        {
                            StatusMessage = $"Waiting {result.DelaySeconds} seconds before killing...";

                            // provide an undo window: allow user to cancel the pending kill by setting a flag via dialog?
                            var cancelled = false;
                            var cancelTokenSource = new CancellationTokenSource();

                            // open a small modal to allow abort (runs on UI thread)
                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                var undoDlg = new customVPN.Views.KillPendingWindow(result.DelaySeconds);
                                undoDlg.Owner = Application.Current.MainWindow;
                                var res = undoDlg.ShowDialog();
                                if (res == false)
                                {
                                    cancelled = true;
                                }
                            });

                            if (!cancelled)
                            {
                                await Task.Delay(result.DelaySeconds * 1000, cancelTokenSource.Token);
                                await _telemetry.LogEventAsync("vpn_force_kill_initiated", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" }, { "delay", result.DelaySeconds.ToString() } });
                                await _openVpn.ForceKillAsync();
                                StatusMessage = "OpenVPN killed.";
                                await _statsMonitor.StopAsync();
                                await _telemetry.LogEventAsync("vpn_force_kill_completed", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" } });
                                await _notification.ShowAsync("VPN", "OpenVPN force-killed.");
                            }
                            else
                            {
                                StatusMessage = "Kill cancelled.";
                                await _telemetry.LogEventAsync("vpn_force_kill_cancelled", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" } });
                                await _notification.ShowAsync("VPN", "Force-kill cancelled.");
                            }
                        }
                        else
                        {
                            await _telemetry.LogEventAsync("vpn_force_kill_initiated", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" } });
                            await _openVpn.ForceKillAsync();
                            StatusMessage = "OpenVPN killed.";
                            await _statsMonitor.StopAsync();
                            await _telemetry.LogEventAsync("vpn_force_kill_completed", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" } });
                            await _notification.ShowAsync("VPN", "OpenVPN force-killed.");
                        }
                    }
                    else
                    {
                        StatusMessage = "Stop aborted by user.";
                        await _notification.ShowAsync("VPN", "Stop aborted by user.");
                    }
                }
                else
                {
                    // auto-kill without prompting
                    await _telemetry.LogEventAsync("vpn_force_kill_initiated", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" } });
                    await _openVpn.ForceKillAsync();
                    StatusMessage = "OpenVPN killed (auto).";
                    await _statsMonitor.StopAsync();
                    await _telemetry.LogEventAsync("vpn_force_kill_completed", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" } });
                    await _notification.ShowAsync("VPN", "OpenVPN force-killed (auto).");
                }
            }
            catch (OperationCanceledException)
            {
                StatusMessage = "Kill cancelled.";
                await _telemetry.LogEventAsync("vpn_force_kill_cancelled", new System.Collections.Generic.Dictionary<string, string> { { "config", SelectedConfig?.Name ?? "" } });
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to stop OpenVPN: {ex.Message}";
            }
        }

        private class ConfirmKillWindowResult
        {
            public int DelaySeconds { get; set; }
            public bool DontAskAgain { get; set; }
        }
    }
}
