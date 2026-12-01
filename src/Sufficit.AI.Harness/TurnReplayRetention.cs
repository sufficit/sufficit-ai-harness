namespace Sufficit.AI.Harness;

/// <summary>Bounds replay of completed turns after they leave the transcript.</summary>
/// <param name="Window">Maximum age of a recorded completion.</param>
/// <param name="MaxEntries">Maximum number of recorded completions per conversation.</param>
public sealed record TurnReplayRetention(TimeSpan Window, int MaxEntries);
