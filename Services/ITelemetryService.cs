using System.Collections.Generic;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public interface ITelemetryService
    {
        Task LogEventAsync(string eventName, Dictionary<string, string>? properties = null);
    }
}
