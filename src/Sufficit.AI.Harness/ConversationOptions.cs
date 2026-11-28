namespace Sufficit.AI.Harness;

public sealed record ConversationOptions(int MaxRetainedTurns = 24, int MaxReplayCharacters = 2400);
