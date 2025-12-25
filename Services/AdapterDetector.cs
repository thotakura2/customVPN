using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public class AdapterDetector : IAdapterDetector
    {
        public Task<string?> FindVpnAdapterAliasAsync()
        {
            var adapters = NetworkInterface.GetAllNetworkInterfaces();
            var vpnAdapter = adapters.FirstOrDefault(a =>
            {
                var name = a.Name ?? "";
                var desc = a.Description ?? "";
                return name.Contains("TAP", System.StringComparison.OrdinalIgnoreCase)
                       || desc.Contains("TAP", System.StringComparison.OrdinalIgnoreCase)
                       || name.Contains("Wintun", System.StringComparison.OrdinalIgnoreCase)
                       || desc.Contains("Wintun", System.StringComparison.OrdinalIgnoreCase)
                       || name.Contains("OpenVPN", System.StringComparison.OrdinalIgnoreCase)
                       || desc.Contains("OpenVPN", System.StringComparison.OrdinalIgnoreCase);
            });

            return Task.FromResult<string?>(vpnAdapter?.Name);
        }
    }
}
