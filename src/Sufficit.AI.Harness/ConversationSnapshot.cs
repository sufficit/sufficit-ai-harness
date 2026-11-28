namespace Sufficit.AI.Harness;

/// <summary>Storage owns concurrency across hosts. Load returns a revision and the completed turns.</summary>
public sealed record ConversationSnapshot(int Revision, ConversationTurn[] Turns);
