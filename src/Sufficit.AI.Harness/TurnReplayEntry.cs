namespace Sufficit.AI.Harness;

/// <summary>A completed turn available for replay independently of the transcript.</summary>
public sealed record TurnReplayEntry(Guid TurnId, string InputFingerprint, string Reply, DateTimeOffset CompletedAtUtc);
