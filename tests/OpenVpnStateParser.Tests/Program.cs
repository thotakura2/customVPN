using System;
using customVPN.Services;

Console.WriteLine("Running OpenVpnStateParser self-checks...");

void Check(string line, string? expected)
{
    string? result = null;
    OpenVpnStateParser.ParseManagementLineForState(line, s => result = s, () => { if (result == null) result = "CONNECTED"; });
    var ok = (expected == result);
    Console.WriteLine(ok ? $"PASS: {line} => {result}" : $"FAIL: {line} => {result} (expected {expected})");
    if (!ok) Environment.Exit(2);
}

Check("STATE:1640995200,CONNECTED,SUCCESS,10.8.0.2,172.16.0.1", "CONNECTED");
Check("STATE:1640995201,RECONNECTING,.*", "RECONNECTING");
Check("some RECONNECT: connection reset, waiting", "RECONNECTING");
Check("TLS Error: tls read error", "CONNECTING");
Check("connection reset, retrying", "CONNECTING");
Check("random log line", null);

Console.WriteLine("All checks passed.");
