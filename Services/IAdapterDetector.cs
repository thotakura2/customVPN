using System.Threading.Tasks;

namespace customVPN.Services
{
    public interface IAdapterDetector
    {
        Task<string?> FindVpnAdapterAliasAsync();
    }
}
