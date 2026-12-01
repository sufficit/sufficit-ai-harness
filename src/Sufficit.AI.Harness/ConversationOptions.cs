namespace Sufficit.AI.Harness;

public sealed record ConversationOptions(int MaxRetainedTurns = 24, int MaxReplayCharacters = 2400)
{
    /// <summary>Optional retention for completed turns outside the transcript.</summary>
    public TurnReplayRetention? ReplayRetention { get; init; }

    /// <summary>Prevents overlapping submissions with the same conversation and turn ID in this runtime.</summary>
    public bool PreventConcurrentDuplicateTurns { get; init; }

    /// <summary>Allows a typed stream to save output explicitly limited or filtered by the provider.</summary>
    /// <remarks>By default incomplete text is visible to the observer but is not finalized or saved.</remarks>
    public bool AllowIncompleteModelResponse { get; init; }

    /// <summary>Optional policy for the history that fits the replay budget before inference.</summary>
    public HistoryPreparationHook<ConversationTurn>? PrepareHistory { get; init; }

    /// <summary>Observes history preparation synchronously before each inference request.</summary>
    /// <remarks>Observer exceptions are ignored so inference can proceed.</remarks>
    public Action<HistoryPrepared>? OnHistoryPrepared { get; init; }
}
