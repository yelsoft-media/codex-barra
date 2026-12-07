namespace CodexBarra;

internal static class CliLocator
{
    public static string Find(string? configured, string local, string roaming, string? path, Func<string, bool> exists)
    {
        if (!string.IsNullOrWhiteSpace(configured)) {
            var explicitFile = Environment.ExpandEnvironmentVariables(configured.Trim().Trim('"'));
            if (Path.IsPathFullyQualified(explicitFile) && Path.GetExtension(explicitFile).Equals(".exe", StringComparison.OrdinalIgnoreCase) && exists(explicitFile)) return explicitFile;
            throw new InvalidOperationException("CODEX_CLI_PATH debe apuntar a un codex.exe existente, usando una ruta completa.");
        }
        var candidates = new List<string> { Path.Combine(local, "Programs", "OpenAI", "Codex", "bin", "codex.exe") };
        AddNpm(candidates, Path.Combine(roaming, "npm"));
        foreach (var entry in (path ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)) {
            var dir = entry.Trim().Trim('"');
            if (!Path.IsPathFullyQualified(dir)) continue;
            candidates.Add(Path.Combine(dir, "codex.exe"));
            AddNpm(candidates, dir);
        }
        foreach (var candidate in candidates) if (exists(candidate)) return candidate;
        throw new InvalidOperationException("Falta Codex CLI. Instálalo desde la guía oficial y ejecuta codex login con tu cuenta de ChatGPT. Consulta Ayuda de configuración en el menú.");
    }

    private static void AddNpm(List<string> candidates, string prefix)
    {
        var root = Path.Combine(prefix, "node_modules", "@openai", "codex");
        candidates.Add(Path.Combine(root, "node_modules", "@openai", "codex-win32-x64", "vendor", "x86_64-pc-windows-msvc", "bin", "codex.exe"));
        candidates.Add(Path.Combine(root, "vendor", "x86_64-pc-windows-msvc", "bin", "codex.exe"));
    }
}
