using System.Threading.Tasks;

namespace customVPN.Services
{
    public interface IFirewallRuleManager
    {
        Task ApplyProtectionRulesAsync(string appExecutablePath, string vpnAdapterName);
        Task RemoveProtectionRulesAsync(string appExecutablePath);
        Task<string?> DetectVpnAdapterAliasAsync();
    }
}
