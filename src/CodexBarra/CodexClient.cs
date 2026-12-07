using System.Diagnostics;
using System.Text.Json;

namespace CodexBarra;

internal static class CodexClient
{
    public static string FindExecutable()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return CliLocator.Find(Environment.GetEnvironmentVariable("CODEX_CLI_PATH"), local, roaming,
            Environment.GetEnvironmentVariable("PATH"), File.Exists);
    }

    public static async Task<UsageSnapshot> ReadAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(25));
        var ct = timeout.Token;
        var info = new ProcessStartInfo(FindExecutable(), "app-server") {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = Path.GetTempPath()
        };
        using var process = Process.Start(info) ?? throw new IOException("No se pudo abrir Codex CLI.");
        // Drain stderr without storing it; it may contain local configuration details.
        var drain = Task.Run(async () => { try { while (await process.StandardError.ReadLineAsync(ct) is not null) { } } catch { } });
        try
        {
            await process.StandardInput.WriteLineAsync("{\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"codex_windows_meter\",\"title\":\"Codex Barra\",\"version\":\"1.1.0\"}}}");
            await ReadResponse(process, 1, ct);
            await process.StandardInput.WriteLineAsync("{\"method\":\"initialized\"}");
            await process.StandardInput.WriteLineAsync("{\"id\":2,\"method\":\"account/rateLimits/read\"}");
            var response = await ReadResponse(process, 2, ct);
            return UsageSnapshot.Parse(response);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        { throw new TimeoutException("Codex no respondió en 25 segundos. Se volverá a intentar."); }
        finally
        {
            try { process.StandardInput.Close(); } catch { }
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
            try { await process.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3)); } catch { }
            timeout.Cancel();
            await drain;
        }
    }

    private static async Task<string> ReadResponse(Process process, int id, CancellationToken ct)
    {
        while (await process.StandardOutput.ReadLineAsync(ct) is { } line)
        {
            using var doc = JsonDocument.Parse(line);
            if (!doc.RootElement.TryGetProperty("id", out var responseId) || responseId.ValueKind != JsonValueKind.Number || !responseId.TryGetInt32(out var value) || value != id) continue;
            if (doc.RootElement.TryGetProperty("error", out _))
                throw new InvalidOperationException("No se pudo consultar el uso. Comprueba la sesión y la conexión de Codex CLI.");
            return line;
        }
        throw new IOException("Codex cerró la conexión antes de devolver los límites.");
    }
}
