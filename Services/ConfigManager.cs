using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using customVPN.Models;

namespace customVPN.Services
{
    public class ConfigManager : IConfigManager
    {
        private readonly string _storePath;
        private readonly string _settingsPath;

        public ConfigManager()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var basePath = Path.Combine(appData, "customVPN");
            _storePath = Path.Combine(basePath, "configs");
            _settingsPath = Path.Combine(basePath, "settings.json");
            Directory.CreateDirectory(_storePath);
        }

        public async Task<VpnConfigModel> ImportOvpnAsync(string sourceFilePath)
        {
            var fileName = Path.GetFileName(sourceFilePath);
            var dest = Path.Combine(_storePath, fileName);
            using (var src = File.OpenRead(sourceFilePath))
            using (var dst = File.Create(dest))
            {
                await src.CopyToAsync(dst).ConfigureAwait(false);
            }

            return new VpnConfigModel { Name = Path.GetFileNameWithoutExtension(fileName), Path = dest };
        }

        public Task<IEnumerable<VpnConfigModel>> ListConfigsAsync()
        {
            var files = Directory.GetFiles(_storePath, "*.ovpn");
            var list = new List<VpnConfigModel>();
            foreach (var f in files)
            {
                list.Add(new VpnConfigModel { Name = Path.GetFileNameWithoutExtension(f), Path = f });
            }
            return Task.FromResult<IEnumerable<VpnConfigModel>>(list);
        }

        public async Task SaveSettingsAsync(SettingsModel settings)
        {
            var opts = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(settings, opts);
            await File.WriteAllTextAsync(_settingsPath, json).ConfigureAwait(false);
        }

        public async Task<SettingsModel> LoadSettingsAsync()
        {
            try
            {
                if (!File.Exists(_settingsPath)) return new SettingsModel();
                var json = await File.ReadAllTextAsync(_settingsPath).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(json)) return new SettingsModel();
                return JsonSerializer.Deserialize<SettingsModel>(json) ?? new SettingsModel();
            }
            catch
            {
                return new SettingsModel();
            }
        }
    }
}
