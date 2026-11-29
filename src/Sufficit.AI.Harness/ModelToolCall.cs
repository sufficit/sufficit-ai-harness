namespace Sufficit.AI.Harness;

/// <summary>
/// A tool call assembled by the adapter. Arguments are the raw provider text
/// so the host can diagnose malformed output. A provider may omit the call ID.
/// </summary>
public sealed record ModelToolCall(string Name, string Arguments, string? CallId = null) : ModelResponseEvent;
