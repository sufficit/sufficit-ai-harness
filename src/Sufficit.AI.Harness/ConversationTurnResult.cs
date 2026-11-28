namespace Sufficit.AI.Harness;

public sealed record ConversationTurnResult(Guid TurnId, ConversationTurnStatus Status, string? Reply = null);
