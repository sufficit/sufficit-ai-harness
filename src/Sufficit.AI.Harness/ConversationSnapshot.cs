using System.Text.Json.Serialization;

namespace Sufficit.AI.Harness;

/// <summary>Storage owns concurrency across hosts. Load returns a revision and the completed turns.</summary>
public sealed record ConversationSnapshot(int Revision, ConversationTurn[] Turns)
{
    /// <summary>Optional completed replies stored atomically with this revision.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TurnReplayEntry[]? ReplayEntries { get; init; }
}
