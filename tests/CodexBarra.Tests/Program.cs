using CodexBarra;

var count = 0;
void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); count++; }
string Window(double used, int mins) => $$"""{"usedPercent":{{used.ToString(System.Globalization.CultureInfo.InvariantCulture)}},"windowDurationMins":{{mins}},"resetsAt":1796934221}""";
string Snapshot(string primary, string secondary) => $$"""{"primary":{{primary}},"secondary":{{secondary}}}""";
var standard = Snapshot(Window(6, 300), Window(22, 10080));
var parsed = UsageSnapshot.Parse("{\"rateLimits\":" + standard + "}");
Check(parsed.FiveHours?.Remaining == 94 && parsed.Weekly?.Remaining == 78, "restante real de ambas ventanas");
Check(parsed.Weekly?.ResetsAt == DateTimeOffset.FromUnixTimeSeconds(1796934221), "reinicio en segundos Unix");
parsed = UsageSnapshot.Parse("{\"rateLimits\":" + Snapshot(Window(22, 10080), Window(6, 300)) + "}");
Check(parsed.FiveHours?.Remaining == 94 && parsed.Weekly?.Remaining == 78, "ventanas invertidas");
parsed = UsageSnapshot.Parse("{\"rateLimits\":" + Snapshot("null", Window(22, 10080)) + "}");
Check(parsed.FiveHours is null && parsed.Weekly?.Remaining == 78, "ventana ausente no inventa porcentaje");
parsed = UsageSnapshot.Parse("{\"rateLimitsByLimitId\":{\"codex\":" + standard + ",\"codex_spark\":" + Snapshot(Window(99, 300), "null") + "}}");
Check(parsed.FiveHours?.Remaining == 94, "selecciona codex entre varios buckets");
parsed = UsageSnapshot.Parse("{\"rateLimits\":" + Snapshot(Window(100, 300), Window(0, 10080)) + "}");
Check(parsed.FiveHours?.Remaining == 0 && parsed.Weekly?.Remaining == 100, "cero y cien validos");
parsed = UsageSnapshot.Parse("{\"rateLimits\":" + Snapshot(Window(130, 300), Window(-5, 10080)) + "}");
Check(parsed.FiveHours is null && parsed.Weekly is null, "porcentajes fuera de rango no se presentan como validos");
parsed = UsageSnapshot.Parse("{\"rateLimits\":" + Snapshot(Window(6, 15), "null") + "}");
Check(parsed.FiveHours is null && parsed.Weekly is null, "otra duracion no se etiqueta como cinco horas");
parsed = UsageSnapshot.Parse("{\"rateLimits\":{\"primary\":{\"usedPercent\":\"bad\",\"windowDurationMins\":300},\"secondary\":null}}");
Check(parsed.FiveHours is null, "dato mal formado no se muestra como porcentaje");
parsed = UsageSnapshot.Parse("{\"rateLimits\":{\"primary\":{\"usedPercent\":null,\"windowDurationMins\":300},\"secondary\":null}}");
Check(parsed.FiveHours is null, "dato null no se muestra como porcentaje");
var local = Path.GetFullPath("test-user/local");
var roaming = Path.GetFullPath("test-user/roaming");
var custom = Path.GetFullPath("custom-tools");
var nativeExe = Path.Combine(local, "Programs", "OpenAI", "Codex", "bin", "codex.exe");
var npmExe = Path.Combine(roaming, "npm", "node_modules", "@openai", "codex", "node_modules", "@openai", "codex-win32-x64", "vendor", "x86_64-pc-windows-msvc", "bin", "codex.exe");
var customNpm = Path.Combine(custom, "node_modules", "@openai", "codex", "node_modules", "@openai", "codex-win32-x64", "vendor", "x86_64-pc-windows-msvc", "bin", "codex.exe");
Check(CliLocator.Find(null, local, roaming, null, f => f == nativeExe) == nativeExe, "instalacion nativa de otro usuario");
Check(CliLocator.Find(null, local, roaming, null, f => f == npmExe) == npmExe, "npm de otro usuario");
Check(CliLocator.Find(null, local, roaming, custom, f => f == customNpm) == customNpm, "prefijo npm personalizado");
var explicitExe = Path.Combine(custom, "codex.exe");
Check(CliLocator.Find(explicitExe, local, roaming, null, f => f == explicitExe) == explicitExe, "ruta explicita configurable");
Check(CliLocator.Find(null, local, roaming, custom, f => f == explicitExe) == explicitExe, "ejecutable en PATH");
bool missing = false;
try { CliLocator.Find(null, local, roaming, null, _ => false); } catch (InvalidOperationException) { missing = true; }
Check(missing, "CLI ausente informa requisito sin pedir credenciales");
bool invalidOverride = false;
try { CliLocator.Find(explicitExe, local, roaming, null, f => f == nativeExe); } catch (InvalidOperationException) { invalidOverride = true; }
Check(invalidOverride, "ruta explicita invalida no consulta otra instalacion");
Console.WriteLine($"{count} pruebas correctas");
