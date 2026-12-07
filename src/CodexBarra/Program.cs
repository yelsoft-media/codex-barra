using System.Text.Json;

namespace CodexBarra;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--check")
        {
            try {
                var snapshot = CodexClient.ReadAsync(CancellationToken.None).GetAwaiter().GetResult();
                File.WriteAllText(args[1], JsonSerializer.Serialize(new { status = "ok", snapshot.FiveHours, snapshot.Weekly, checkedAt = DateTimeOffset.Now }, new JsonSerializerOptions { WriteIndented = true }));
            } catch (Exception ex) {
                File.WriteAllText(args[1], JsonSerializer.Serialize(new { status = "error", message = ex.Message }));
                Environment.ExitCode = 1;
            }
            return;
        }
        using var mutex = new Mutex(true, @"Local\CodexBarra.DesktopMeter", out bool first);
        if (!first) return;
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MeterForm());
    }
}
