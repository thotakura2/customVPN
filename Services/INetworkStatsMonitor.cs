using System;
using System.Threading;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public interface INetworkStatsMonitor
    {
        event Action<long, long>? StatsUpdated; // upload, download bytes/sec
        Task StartMonitoringAsync(string? adapterName, TimeSpan pollInterval, CancellationToken ct);
        Task StopAsync();
    }
}
