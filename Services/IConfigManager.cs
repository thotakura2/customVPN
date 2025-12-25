using System.Collections.Generic;
using System.Threading.Tasks;
using customVPN.Models;

namespace customVPN.Services
{
    public interface IConfigManager
    {
        Task<VpnConfigModel> ImportOvpnAsync(string sourceFilePath);
        Task<IEnumerable<VpnConfigModel>> ListConfigsAsync();

        // Settings persistence
        Task SaveSettingsAsync(SettingsModel settings);
        Task<SettingsModel> LoadSettingsAsync();
    }
}
