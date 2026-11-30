namespace Sufficit.AI.Harness;

public sealed record ConversationTurnResult(Guid TurnId, ConversationTurnStatus Status, string? Reply = null)
{
    /// <summary>
    /// True when a completed turn returns the reply already stored for this turn ID.
    /// </summary>
    public bool WasReplayed { get; init; }
}
