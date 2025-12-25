using System;
using System.Threading;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public interface IOpenVpnController
    {
        event Action<string>? LogLineReceived;
        event Action? Connected;
        event Action? Disconnected;
        event Action<string>? StateChanged;

        bool IsRunning { get; }

        Task StartAsync(string openVpnExePath, string ovpnConfigPath, CancellationToken ct = default);
        Task StartWithManagementAsync(string openVpnExePath, string ovpnConfigPath, int managementPort = 7505, CancellationToken ct = default);
        /// <summary>
        /// Attempts a graceful stop using the management channel. Returns true if the process exited gracefully.
        /// If returns false the caller may call ForceKillAsync to kill the process.
        /// </summary>
        Task<bool> StopAsync(string? managementSignal = "SIGTERM");
        /// <summary>
        /// Forcefully kills the OpenVPN process (fallback).
        /// </summary>
        Task ForceKillAsync();
        Task<int?> GetProcessIdAsync();
    }
}
