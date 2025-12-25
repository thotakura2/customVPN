using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public interface ILogStreamReader
    {
        event Action<string>? LineReceived;
        Task StreamAsync(StreamReader reader, CancellationToken ct = default);
    }
}
