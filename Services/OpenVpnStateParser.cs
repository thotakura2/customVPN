using System;

namespace customVPN.Services
{
    public static class OpenVpnStateParser
    {
        /// <summary>
        /// Parse a management output line and return a normalized state string (e.g., "CONNECTED", "RECONNECTING", "CONNECTING")
        /// or null if no state detected.
        /// </summary>
        public static string? ParseStateFromManagementLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;

            try
            {
                // STATE lines: "STATE:timestamp,STATE,DESCRIPTION,..."
                if (line.StartsWith("STATE:", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = line.Split(',');
                    if (parts.Length >= 2)
                    {
                        var state = parts[1].Trim();
                        if (!string.IsNullOrEmpty(state)) return state.ToUpperInvariant();
                    }
                }

                // Fallback heuristics
                var lower = line.ToLowerInvariant();
                if (lower.Contains("reconnect") || lower.Contains("reconnecting")) return "RECONNECTING";
                if (lower.Contains("connecting") || lower.Contains("connection reset")) return "CONNECTING";
            }
            catch
            {
                // ignore parse errors
            }

            return null;
        }

        /// <summary>
        /// Parse a management output line and invoke callbacks for detected states.
        /// </summary>
        public static void ParseManagementLineForState(string line, Action<string>? stateChangedCallback, Action? connectedCallback)
        {
            if (string.IsNullOrEmpty(line)) return;

            try
            {
                // STATE lines: "STATE:timestamp,STATE,DESCRIPTION,..."
                if (line.StartsWith("STATE:", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = line.Split(',');
                    if (parts.Length >= 2)
                    {
                        var state = parts[1].Trim();
                        if (!string.IsNullOrEmpty(state))
                        {
                            stateChangedCallback?.Invoke(state.ToUpperInvariant());
                            if (state.Equals("CONNECTED", StringComparison.OrdinalIgnoreCase)) connectedCallback?.Invoke();
                            return;
                        }
                    }
                }

                // Fallback heuristics
                var lower = line.ToLowerInvariant();
                if (lower.Contains("reconnect") || lower.Contains("reconnecting"))
                {
                    stateChangedCallback?.Invoke("RECONNECTING");
                    return;
                }
                if (lower.Contains("connecting") || lower.Contains("connection reset") || lower.Contains("retry"))
                {
                    stateChangedCallback?.Invoke("CONNECTING");
                    return;
                }
            }
            catch
            {
                // ignore parse errors
            }
        }
    }
}
