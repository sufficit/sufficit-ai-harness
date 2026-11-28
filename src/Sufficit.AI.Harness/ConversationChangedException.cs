namespace Sufficit.AI.Harness;

public sealed class ConversationChangedException()
    : InvalidOperationException("Another turn was committed in this conversation.");
