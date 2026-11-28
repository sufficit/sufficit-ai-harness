namespace Sufficit.AI.Harness;

public sealed record InferenceRequest(string Instructions, IReadOnlyList<ConversationTurn> History, string User);
