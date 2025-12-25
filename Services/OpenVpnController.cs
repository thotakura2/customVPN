using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace customVPN.Services
{
    public class OpenVpnController : IOpenVpnController
    {
        private Process? _process;
        private CancellationTokenSource? _cts;
        private readonly ILogStreamReader _logReader;

        // Management channel resources
        private TcpClient? _mgmtClient;
        private StreamWriter? _mgmtWriter;
        private string? _tempConfigPath;
        private int _managementPort;

        public event Action<string>? LogLineReceived;
        public event Action? Connected;
        public event Action? Disconnected;
        public event Action<string>? StateChanged;

        public bool IsRunning => _process != null && !_process.HasExited;

        public OpenVpnController(ILogStreamReader logReader)
        {
            _logReader = logReader ?? throw new ArgumentNullException(nameof(logReader));
            _logReader.LineReceived += s => LogLineReceived?.Invoke(s);
        }

        public async Task StartAsync(string openVpnExePath, string ovpnConfigPath, CancellationToken ct = default)
        {
            if (IsRunning) return;

            var args = $"--config \"{ovpnConfigPath}\" --log -";
            var psi = new ProcessStartInfo(openVpnExePath, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _process.Exited += Process_Exited;

            _process.Start();

            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _ = Task.Run(() => _logReader.StreamAsync(_process.StandardOutput, _cts.Token));
            _ = Task.Run(() => _logReader.StreamAsync(_process.StandardError, _cts.Token));

            LogLineReceived += OnLogLine;
        }

        public async Task StartWithManagementAsync(string openVpnExePath, string ovpnConfigPath, int managementPort = 7505, CancellationToken ct = default)
        {
            if (IsRunning) return;

            _managementPort = managementPort;

            try
            {
                // Insert management directive into a temporary config file
                _tempConfigPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".ovpn");
                var sb = new StringBuilder();
                sb.AppendLine($"management 127.0.0.1 {managementPort}");
                sb.AppendLine("management-query-passwords");
                sb.AppendLine("management-hold");
                sb.AppendLine(File.ReadAllText(ovpnConfigPath));
                File.WriteAllText(_tempConfigPath, sb.ToString());
            }
            catch (UnauthorizedAccessException ex)
            {
                LogLineReceived?.Invoke($"Permission error: {ex.Message}");
                StateChanged?.Invoke("ERROR");
                Disconnected?.Invoke();
                return;
            }
            catch (Exception ex)
            {
                LogLineReceived?.Invoke($"Failed to prepare config: {ex.Message}");
                StateChanged?.Invoke("ERROR");
                Disconnected?.Invoke();
                return;
            }

            var args = $"--config \"{_tempConfigPath}\" --log -";
            var psi = new ProcessStartInfo(openVpnExePath, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            try
            {
                _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
                _process.Exited += Process_Exited;
                _process.Start();
            }
            catch (Exception ex)
            {
                LogLineReceived?.Invoke($"Failed to start OpenVPN: {ex.Message}");
                StateChanged?.Invoke("ERROR");
                Disconnected?.Invoke();
                return;
            }

            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _ = Task.Run(() => _logReader.StreamAsync(_process.StandardOutput, _cts.Token));
            _ = Task.Run(() => _logReader.StreamAsync(_process.StandardError, _cts.Token));

            // attempt to talk to management channel
            _ = Task.Run(async () => await MonitorManagementAsync(managementPort, _cts.Token));

            LogLineReceived += OnLogLine;
        }

        private async Task MonitorManagementAsync(int port, CancellationToken ct)
        {
            try
            {
                await Task.Delay(500, ct).ConfigureAwait(false);
                _mgmtClient = new TcpClient();
                await _mgmtClient.ConnectAsync("127.0.0.1", port, ct).ConfigureAwait(false);
                var ns = _mgmtClient.GetStream();
                var sr = new StreamReader(ns, Encoding.ASCII);
                _mgmtWriter = new StreamWriter(ns, Encoding.ASCII) { AutoFlush = true };

                // Read initial banner lines until a blank or prompt
                while (!ct.IsCancellationRequested)
                {
                    var line = await sr.ReadLineAsync().ConfigureAwait(false);
                    if (line == null) break;
                    LogLineReceived?.Invoke(line);
                    // management prompt usually '>' or similar; break when prompt arrived
                    if (line.StartsWith(">")) break;
                    // small delay to avoid busy loop
                    if (sr.Peek() <= 0) break;
                }

                // we want to send commands to query status continuously
                // start by sending 'state' and subscribe to lines
                _ = Task.Run(async () =>
                {
                    try
                    {
                        while (!ct.IsCancellationRequested)
                        {
                            try
                            {
                                await _mgmtWriter.WriteLineAsync("state\n").ConfigureAwait(false);
                                // read lines for a short period
                                var readDeadline = DateTime.UtcNow.AddMilliseconds(500);
                                while (DateTime.UtcNow < readDeadline)
                                {
                                    if (ns.DataAvailable)
                                    {
                                        var l = await sr.ReadLineAsync().ConfigureAwait(false);
                                        if (l == null) break;
                                        LogLineReceived?.Invoke(l);
                                        // parse using OpenVpnStateParser
                                        OpenVpnStateParser.ParseManagementLineForState(l, StateChanged, Connected);
                                    }
                                    else
                                    {
                                        await Task.Delay(50, ct).ConfigureAwait(false);
                                    }
                                }
                            }
                            catch (IOException ex)
                            {
                                LogLineReceived?.Invoke($"Network error: {ex.Message}");
                                StateChanged?.Invoke("ERROR");
                                Disconnected?.Invoke();
                                break;
                            }
                            catch (Exception ex)
                            {
                                LogLineReceived?.Invoke($"Mgmt poll error: {ex.Message}");
                            }

                            await Task.Delay(1500, ct).ConfigureAwait(false);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogLineReceived?.Invoke($"Mgmt monitor error: {ex.Message}");
                        StateChanged?.Invoke("ERROR");
                        Disconnected?.Invoke();
                    }
                });
            }
            catch (SocketException ex)
            {
                LogLineReceived?.Invoke($"Management channel network error: {ex.Message}");
                StateChanged?.Invoke("ERROR");
                Disconnected?.Invoke();
            }
            catch (Exception ex)
            {
                LogLineReceived?.Invoke($"Management channel error: {ex.Message}");
                StateChanged?.Invoke("ERROR");
                Disconnected?.Invoke();
            }
        }

        private void OnLogLine(string line)
        {
            if (line.Contains("Initialization Sequence Completed") || line.Contains("CONNECTED,SUCCESS"))
            {
                Connected?.Invoke();
            }
        }

        public async Task<bool> StopAsync(string? managementSignal = "SIGTERM")
        {
            if (!IsRunning) return true;

            // Try graceful stop via management channel
            try
            {
                if (_mgmtWriter != null)
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(managementSignal))
                        {
                            await _mgmtWriter.WriteLineAsync($"signal {managementSignal}").ConfigureAwait(false);
                        }
                        else
                        {
                            await _mgmtWriter.WriteLineAsync("exit").ConfigureAwait(false);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogLineReceived?.Invoke($"Failed to send management command: {ex.Message}");
                    }

                    // wait for process to exit gracefully
                    var exited = _process?.WaitForExit(5000) ?? true;
                    if (exited)
                    {
                        CleanupResources();
                        return true;
                    }
                }
            }
            catch { }

            return false;
        }

        public async Task ForceKillAsync()
        {
            if (!IsRunning) return;

            // Fallback: attempt to close gracefully, then kill
            try
            {
                _process?.CloseMainWindow();
            }
            catch { }

            try
            {
                if (_process != null && !_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                }
            }
            catch { }

            CleanupResources();
        }

        private void Process_Exited(object? sender, EventArgs e)
        {
            // ensure cleanup when process exits unexpectedly
            CleanupResources();
            Disconnected?.Invoke();
        }

        private void CleanupResources()
        {
            try
            {
                _cts?.Cancel();
            }
            catch { }

            try
            {
                _mgmtWriter?.Dispose();
                _mgmtWriter = null;
            }
            catch { }

            try
            {
                if (_mgmtClient != null)
                {
                    _mgmtClient.Close();
                    _mgmtClient.Dispose();
                    _mgmtClient = null;
                }
            }
            catch { }

            try
            {
                if (!string.IsNullOrEmpty(_tempConfigPath) && File.Exists(_tempConfigPath))
                {
                    File.Delete(_tempConfigPath);
                    _tempConfigPath = null;
                }
            }
            catch { }

            try
            {
                _process?.Dispose();
                _process = null;
            }
            catch { }
        }

        public Task<int?> GetProcessIdAsync() => Task.FromResult<int?>(_process?.Id);
    }
}
