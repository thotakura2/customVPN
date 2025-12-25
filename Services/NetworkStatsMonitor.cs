using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public class NetworkStatsMonitor : INetworkStatsMonitor
    {
        private CancellationTokenSource? _cts;
        public event Action<long, long>? StatsUpdated;

        public async Task StartMonitoringAsync(string? adapterName, TimeSpan pollInterval, CancellationToken ct)
        {
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var token = _cts.Token;

            long prevSent = 0, prevRecv = 0;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var ni = NetworkInterface.GetAllNetworkInterfaces()
                        .FirstOrDefault(n => string.IsNullOrEmpty(adapterName) || n.Name == adapterName);

                    if (ni != null)
                    {
                        var stats = ni.GetIPv4Statistics();
                        var sent = stats.BytesSent;
                        var recv = stats.BytesReceived;

                        if (prevSent == 0 && prevRecv == 0)
                        {
                            prevSent = sent;
                            prevRecv = recv;
                        }
                        else
                        {
                            var sentPerSec = (long)((sent - prevSent) / Math.Max(1.0, pollInterval.TotalSeconds));
                            var recvPerSec = (long)((recv - prevRecv) / Math.Max(1.0, pollInterval.TotalSeconds));
                            StatsUpdated?.Invoke(sentPerSec, recvPerSec);
                            prevSent = sent;
                            prevRecv = recv;
                        }
                    }
                }
                catch
                {
                }

                await Task.Delay(pollInterval, token).ConfigureAwait(false);
            }
        }

        public Task StopAsync()
        {
            _cts?.Cancel();
            return Task.CompletedTask;
        }
    }
}
