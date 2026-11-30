using System.Text.Json;

namespace Sufficit.AI.Harness;

/// <summary>A host-observed result to return to a provider adapter after a tool call.</summary>
public sealed record ModelToolResult
{
    /// <summary>Creates a result with an independent copy of its JSON payload.</summary>
    /// <param name="callId">The provider call ID, or a stable ID assigned by the host when omitted.</param>
    /// <param name="outcome">Whether the host confirmed success, rejection, or an uncertain outcome.</param>
    /// <param name="payload">The host-owned data sent back to the model.</param>
    public ModelToolResult(string callId, ModelToolOutcome outcome, JsonElement payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(callId);
        if (!Enum.IsDefined(outcome)) throw new ArgumentOutOfRangeException(nameof(outcome));
        if (payload.ValueKind == JsonValueKind.Undefined) throw new ArgumentException("A JSON payload is required.", nameof(payload));

        CallId = callId;
        Outcome = outcome;
        Payload = payload.Clone();
    }

    public string CallId { get; }
    public ModelToolOutcome Outcome { get; }
    public JsonElement Payload { get; }
}
