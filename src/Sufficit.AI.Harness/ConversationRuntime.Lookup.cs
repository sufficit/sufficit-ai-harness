namespace Sufficit.AI.Harness;

public sealed partial class ConversationRuntime
{
    /// <summary>Looks up a turn by ID without running or saving it.</summary>
    /// <remarks>
    /// A saved reply takes precedence over locally observed activity. The caller authorizes access
    /// to the conversation and chooses whether to retry when the result is unknown.
    /// </remarks>
    public async ValueTask<ConversationTurnLookupResult> LookupTurnAsync(string id, Guid turnId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ValidateTurnId(turnId);
        cancellationToken.ThrowIfCancellationRequested();

        // Keep evidence of local activity even if the turn exits while storage is being read.
        var wasInProgress = false;
        if (_activeTurns is { } activeTurns)
        {
            lock (activeTurns) wasInProgress = activeTurns.ContainsKey((id, turnId));
        }

        var snapshot = await _storage.LoadAsync(id, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (FindRecordedReply(snapshot, turnId, text: null) is { } reply)
            return new(turnId, ConversationTurnLookupStatus.Completed, reply);

        return new(turnId, wasInProgress ? ConversationTurnLookupStatus.InProgress : ConversationTurnLookupStatus.Unknown);
    }
}
