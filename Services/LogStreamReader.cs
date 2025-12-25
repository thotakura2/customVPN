using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public class LogStreamReader : ILogStreamReader
    {
        public event Action<string>? LineReceived;

        public async Task StreamAsync(StreamReader reader, CancellationToken ct = default)
        {
            // Read lines asynchronously until the stream ends or cancellation requested.
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync().ConfigureAwait(false);
                    if (line == null) break;
                    LineReceived?.Invoke(line);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                // Surface read errors to subscribers
                LineReceived?.Invoke($"Log read error: {ex.Message}");
            }
        }
    }
}
