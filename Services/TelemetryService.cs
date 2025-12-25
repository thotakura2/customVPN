using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public class TelemetryService : ITelemetryService
    {
        private readonly string _logPath;

        public TelemetryService()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var basePath = Path.Combine(appData, "customVPN");
            Directory.CreateDirectory(basePath);
            _logPath = Path.Combine(basePath, "telemetry.log");
        }

        public async Task LogEventAsync(string eventName, Dictionary<string, string>? properties = null)
        {
            var entry = new
            {
                Timestamp = DateTime.UtcNow,
                Event = eventName,
                Properties = properties
            };

            var line = JsonSerializer.Serialize(entry);
            await File.AppendAllTextAsync(_logPath, line + Environment.NewLine).ConfigureAwait(false);
        }
    }
}
