namespace Sufficit.AI.Harness;

public enum ConversationTurnStatus
{
    Completed,
    Cancelled,
    RecoverableFailure,
    Conflict,
    IncompleteResponse,

    /// <summary>An identical submission is running in this runtime.</summary>
    InProgress,

    /// <summary>The storage adapter reported that the commit outcome is unknown.</summary>
    CommitUnconfirmed
}
