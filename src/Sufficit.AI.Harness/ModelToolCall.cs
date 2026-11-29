using System.Text.Json;

namespace Sufficit.AI.Harness;

/// <summary>
/// A tool call assembled by the adapter. Arguments are the raw provider text
/// so the host can diagnose malformed output. A provider may omit the call ID.
/// </summary>
public sealed record ModelToolCall(string Name, string Arguments, string? CallId = null) : ModelResponseEvent
{
    /// <summary>
    /// Reads any valid JSON root and reports whether it is an object. On
    /// malformed input, <paramref name="value"/> is undefined. A parsed
    /// value remains usable after this method returns.
    /// </summary>
    public ModelToolArgumentsStatus ReadArguments(out JsonElement value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(Arguments)) return ModelToolArgumentsStatus.InvalidJson;

        try
        {
            using var document = JsonDocument.Parse(Arguments);
            value = document.RootElement.Clone();
            return value.ValueKind == JsonValueKind.Object
                ? ModelToolArgumentsStatus.Object
                : ModelToolArgumentsStatus.NotObject;
        }
        catch (JsonException)
        {
            return ModelToolArgumentsStatus.InvalidJson;
        }
    }
}
