namespace Sufficit.AI.Harness;

public sealed partial class ConversationRuntime
{
    /// <summary>
    /// Streams filtered text and provider events to the host. Only the final
    /// assistant text is saved. Replaying a committed turn returns its saved
    /// reply without emitting events or calling the provider or finalizer.
    /// </summary>
    /// <param name="id">Conversation ID.</param>
    /// <param name="turnId">Stable ID for this submission.</param>
    /// <param name="instructions">Host instructions for this inference.</param>
    /// <param name="text">Current user input.</param>
    /// <param name="infer">Provider adapter for this response.</param>
    /// <param name="onEvent">Observer for visible text and raw non-text events.</param>
    /// <param name="finalizeReply">
    /// Optional host callback after successful enumeration. It can supply a
    /// reply for a tool-only turn or return null to skip saving the turn.
    /// </param>
    /// <param name="cancellationToken">Caller cancellation.</param>
    /// <exception cref="ModelResponseException">
    /// The provider emitted an error event. The event is delivered to the
    /// observer before the turn fails, and partial text is discarded.
    /// </exception>
    public Task<ConversationTurnResult> StreamEventsTurnAsync(string id, Guid turnId, string instructions, string text,
        Func<InferenceRequest, CancellationToken, IAsyncEnumerable<ModelResponseEvent>> infer,
        Func<ModelResponseEvent, CancellationToken, ValueTask> onEvent,
        Func<string, CancellationToken, ValueTask<string?>>? finalizeReply = null,
        CancellationToken cancellationToken = default)
    {
        ValidateTurnId(turnId);
        ArgumentNullException.ThrowIfNull(infer);
        ArgumentNullException.ThrowIfNull(onEvent);

        return StreamCoreAsync(id, turnId, instructions, text, infer,
            static item => item is ModelTextDelta delta ? delta.Text ?? "" : null,
            (delta, token) => onEvent(new ModelTextDelta(delta), token), ReportAsync, finalizeReply, cancellationToken);

        async ValueTask ReportAsync(ModelResponseEvent item, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(item);
            await onEvent(item, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (item is ModelResponseError error) throw new ModelResponseException(error);
        }
    }
}
