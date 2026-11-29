namespace Sufficit.AI.Harness;

public sealed record ConversationOptions(int MaxRetainedTurns = 24, int MaxReplayCharacters = 2400)
{
    /// <summary>Optional policy for the history that fits the replay budget before inference.</summary>
    public HistoryPreparationHook<ConversationTurn>? PrepareHistory { get; init; }

    /// <summary>Observes history preparation synchronously before each inference request.</summary>
    /// <remarks>Observer exceptions are ignored so inference can proceed.</remarks>
    public Action<HistoryPrepared>? OnHistoryPrepared { get; init; }
}
