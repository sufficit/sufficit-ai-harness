namespace Sufficit.AI.Harness;

/// <summary>The turn lookup status and the saved reply when completed.</summary>
public sealed record ConversationTurnLookupResult(Guid TurnId, ConversationTurnLookupStatus Status, string? Reply = null);
