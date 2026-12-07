using System.Text.Json;

namespace CodexBarra;

public sealed record UsageWindow(int Remaining, DateTimeOffset? ResetsAt);
public sealed record UsageSnapshot(UsageWindow? FiveHours, UsageWindow? Weekly)
{
    public static UsageSnapshot Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("result", out var result)) root = result;
        JsonElement bucket;
        if (root.TryGetProperty("rateLimitsByLimitId", out var buckets) &&
            buckets.ValueKind == JsonValueKind.Object && buckets.TryGetProperty("codex", out bucket)) { }
        else if (!root.TryGetProperty("rateLimits", out bucket)) return new(null, null);
        if (bucket.ValueKind != JsonValueKind.Object) return new(null, null);
        if (bucket.TryGetProperty("limitId", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() != "codex") return new(null, null);
        UsageWindow? five = null, weekly = null;
        foreach (var key in new[] { "primary", "secondary" })
        {
            if (!bucket.TryGetProperty(key, out var window) || window.ValueKind != JsonValueKind.Object) continue;
            if (!window.TryGetProperty("usedPercent", out var used) || used.ValueKind != JsonValueKind.Number || !used.TryGetDouble(out var percent) || !double.IsFinite(percent) || percent < 0 || percent > 100) continue;
            if (!window.TryGetProperty("windowDurationMins", out var duration) || duration.ValueKind != JsonValueKind.Number || !duration.TryGetInt32(out var minutes)) continue;
            DateTimeOffset? reset = null;
            if (window.TryGetProperty("resetsAt", out var time) && time.ValueKind == JsonValueKind.Number && time.TryGetInt64(out var seconds))
            {
                try { reset = DateTimeOffset.FromUnixTimeSeconds(seconds); } catch (ArgumentOutOfRangeException) { }
            }
            var value = new UsageWindow((int)Math.Floor(100 - percent), reset);
            if (minutes == 300) five = value;
            if (minutes == 10080) weekly = value;
        }
        return new(five, weekly);
    }
}
