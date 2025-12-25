using System.Collections.Generic;

namespace customVPN.Models
{
    public class SettingsModel
    {
        public string OpenVpnExePath { get; set; } = @"C:\Program Files\OpenVPN\bin\openvpn.exe";
        public List<ProtectedAppModel> ProtectedApps { get; set; } = new List<ProtectedAppModel>();
        public string PreferredStopSignal { get; set; } = "SIGTERM";
        public bool ConfirmBeforeForceKill { get; set; } = true;
    }
}
