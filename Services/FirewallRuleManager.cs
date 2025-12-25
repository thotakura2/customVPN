using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace customVPN.Services
{
    public class FirewallRuleManager : IFirewallRuleManager
    {
        private const string BlockPrefix = "customVPN_BLOCK_";
        private const string AllowPrefix = "customVPN_ALLOW_";

        public async Task ApplyProtectionRulesAsync(string appExecutablePath, string vpnAdapterName)
        {
            var appEsc = EscapeForPowerShell(appExecutablePath);
            var blockName = $"{BlockPrefix}{GuidFor(appExecutablePath)}";
            var allowName = $"{AllowPrefix}{GuidFor(appExecutablePath)}";

            var blockCmd = $"New-NetFirewallRule -DisplayName '{blockName}' -Direction Outbound -Action Block -Program '{appEsc}' -Profile Any";
            await RunPowerShellAsync(blockCmd).ConfigureAwait(false);

            var allowCmd = $"New-NetFirewallRule -DisplayName '{allowName}' -Direction Outbound -Action Allow -Program '{appEsc}' -InterfaceAlias '{EscapeForPowerShell(vpnAdapterName)}' -Profile Any";
            await RunPowerShellAsync(allowCmd).ConfigureAwait(false);
        }

        public async Task RemoveProtectionRulesAsync(string appExecutablePath)
        {
            var id = GuidFor(appExecutablePath);
            var blockName = $"{BlockPrefix}{id}";
            var allowName = $"{AllowPrefix}{id}";

            var removeBlock = $"Get-NetFirewallRule -DisplayName '{blockName}' -ErrorAction SilentlyContinue | Remove-NetFirewallRule -Confirm:$false";
            var removeAllow = $"Get-NetFirewallRule -DisplayName '{allowName}' -ErrorAction SilentlyContinue | Remove-NetFirewallRule -Confirm:$false";

            await RunPowerShellAsync(removeBlock).ConfigureAwait(false);
            await RunPowerShellAsync(removeAllow).ConfigureAwait(false);
        }

        public async Task<string?> DetectVpnAdapterAliasAsync()
        {
            var script = @"
                Get-NetAdapter | Where-Object {
                    $_.Name -match 'TAP|Wintun|OpenVPN' -or $_.InterfaceDescription -match 'TAP|Wintun|OpenVPN'
                } | Select-Object -First 1 -ExpandProperty Name
            ";
            var result = await RunPowerShellAsync(script).ConfigureAwait(false);
            var trimmed = result?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        private static string EscapeForPowerShell(string? input) => (input ?? "").Replace("'", "''");

        private static string GuidFor(string appPath) => Math.Abs(appPath.GetHashCode()).ToString("X");

        private static Task<string?> RunPowerShellAsync(string psCommand)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = $"-NoProfile -NonInteractive -Command \"{psCommand}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            var tcs = new TaskCompletionSource<string?>();
            var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
            var output = "";

            p.OutputDataReceived += (_, e) => { if (e.Data != null) output += e.Data + Environment.NewLine; };
            p.ErrorDataReceived += (_, e) => { if (e.Data != null) output += e.Data + Environment.NewLine; };

            p.Exited += (_, _) =>
            {
                tcs.TrySetResult(output);
                p.Dispose();
            };

            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();

            return tcs.Task;
        }
    }
}
