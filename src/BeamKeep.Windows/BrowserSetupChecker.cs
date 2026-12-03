using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using BeamKeep.Core;
using Microsoft.Win32;

namespace BeamKeep.Windows;

public sealed record BrowserChannelStatus(string BrowserName, bool Ready, string StatusText);

public sealed record BrowserReadinessReport(BrowserChannelStatus Chrome, BrowserChannelStatus Edge, string Summary);

// Read-only browser native-messaging readiness probe (UX_ARCHITECTURE.md).
// Never modifies the registry, user profiles, or %LOCALAPPDATA%\BeamKeep.
public static class BrowserSetupChecker
{
    private const string ChromeRegistryPath = @"Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host";
    private const string EdgeRegistryPath = @"Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host";

    public static async Task<BrowserReadinessReport> CheckCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        string? chromeManifest = ReadUserHostManifestPath(ChromeRegistryPath);
        string? edgeManifest = ReadUserHostManifestPath(EdgeRegistryPath);
        return await CheckManifestsAsync(chromeManifest, edgeManifest, cancellationToken);
    }

    internal static async Task<BrowserReadinessReport> CheckManifestsAsync(string? chromeManifestPath, string? edgeManifestPath, CancellationToken cancellationToken = default)
    {
        var chrome = await CheckChannelAsync("Chrome", chromeManifestPath, cancellationToken);
        var edge = await CheckChannelAsync("Edge", edgeManifestPath, cancellationToken);
        string summary = (chrome.Ready, edge.Ready) switch
        {
            (true, true) => "Chrome and Edge host setup verified (handshake ready).",
            (true, false) => "Chrome host ready · Edge not ready.",
            (false, true) => "Edge host ready · Chrome not ready.",
            _ => "No ready browser host registration found in this Windows account."
        };
        return new(chrome, edge, summary);
    }

    private static string? ReadUserHostManifestPath(string subkeyPath)
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            using var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view);
            using var key = root.OpenSubKey(subkeyPath, writable: false);
            if (key?.GetValue(null, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is string value &&
                !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }
        return null;
    }

    private static async Task<BrowserChannelStatus> CheckChannelAsync(string browserName, string? manifestPath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(manifestPath))
            return new(browserName, false, "Not registered");
        try
        {
            if (!Path.IsPathFullyQualified(manifestPath) || !File.Exists(manifestPath) ||
                (File.GetAttributes(manifestPath) & FileAttributes.ReparsePoint) != 0)
                return new(browserName, false, "Manifest missing or invalid");

            var bytes = File.ReadAllBytes(manifestPath);
            if (bytes.Length is <= 0 or > 65_536)
                return new(browserName, false, "Manifest invalid");

            using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("name", out var nameProp) || nameProp.GetString() != "com.beamkeep.host" ||
                !root.TryGetProperty("type", out var typeProp) || typeProp.GetString() != "stdio" ||
                !root.TryGetProperty("path", out var pathProp) || pathProp.GetString() is not { } hostPath ||
                !root.TryGetProperty("allowed_origins", out var originsProp) || originsProp.ValueKind != JsonValueKind.Array)
            {
                return new(browserName, false, "Manifest invalid");
            }

            string? origin = originsProp.EnumerateArray()
                .Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() : null)
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x) &&
                    x.StartsWith("chrome-extension://", StringComparison.Ordinal) &&
                    x.EndsWith("/", StringComparison.Ordinal));
            if (origin is null)
                return new(browserName, false, "No allowed extension origin");

            if (!Path.IsPathFullyQualified(hostPath) || !File.Exists(hostPath) ||
                (File.GetAttributes(hostPath) & FileAttributes.ReparsePoint) != 0 ||
                !string.Equals(Path.GetFileName(hostPath), "BeamKeep.Host.exe", StringComparison.OrdinalIgnoreCase))
            {
                return new(browserName, false, "Host executable missing");
            }

            bool handshakeOk = await ProbeHostHandshakeAsync(hostPath, origin, cancellationToken);
            return handshakeOk
                ? new(browserName, true, "Ready (handshake verified)")
                : new(browserName, false, "Handshake failed");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException)
        {
            return new(browserName, false, "Registration unreadable");
        }
    }

    private static async Task<bool> ProbeHostHandshakeAsync(string hostExePath, string origin, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(hostExePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add(origin);
        using var process = Process.Start(startInfo);
        if (process is null) return false;
        try
        {
            var requestId = Guid.NewGuid();
            var requestBytes = JsonSerializer.SerializeToUtf8Bytes(
                new NativeRequest(1, requestId, "handshake"), ConfigurationStore.JsonOptions);
            byte[] prefix = new byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(prefix, (uint)requestBytes.Length);
            await process.StandardInput.BaseStream.WriteAsync(prefix, cancellationToken);
            await process.StandardInput.BaseStream.WriteAsync(requestBytes, cancellationToken);
            await process.StandardInput.BaseStream.FlushAsync(cancellationToken);
            process.StandardInput.Close();

            using var output = new MemoryStream();
            var readTask = process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken);
            var errTask = process.StandardError.ReadToEndAsync(cancellationToken);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
            await process.WaitForExitAsync(timeoutCts.Token);
            await readTask;
            string stderr = await errTask;
            if (process.ExitCode != 0 || stderr.Length != 0) return false;

            var all = output.ToArray();
            if (all.Length < 4) return false;
            uint length = BinaryPrimitives.ReadUInt32LittleEndian(all);
            if (length != all.Length - 4 || length > NativeSession.MaximumResponseBytes) return false;
            var response = JsonSerializer.Deserialize<NativeResponse>(all.AsSpan(4), ConfigurationStore.JsonOptions);
            return response is { ProtocolVersion: 1, Status: ProtocolStatus.Ready } && response.RequestId == requestId;
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or JsonException or InvalidOperationException)
        {
            try { if (!process.HasExited) process.Kill(); } catch { }
            return false;
        }
    }
}
