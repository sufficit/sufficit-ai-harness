namespace Sufficit.AI.Harness;

/// <summary>The evidence observed by a read-only turn lookup.</summary>
public enum ConversationTurnLookupStatus
{
    /// <summary>No matching saved reply or local execution was observed.</summary>
    Unknown,

    /// <summary>This runtime observed a tracked execution and found no saved reply.</summary>
    InProgress,

    /// <summary>A saved reply is available.</summary>
    Completed
}
