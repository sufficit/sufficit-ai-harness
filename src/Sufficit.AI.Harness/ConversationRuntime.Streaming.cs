using System.Text;

namespace Sufficit.AI.Harness;

public sealed partial class ConversationRuntime
{
    /// <summary>Reports visible model text as it arrives and commits the final reply when the stream ends.</summary>
    public Task<ConversationTurnResult> StreamTurnAsync(string id, Guid turnId, string instructions, string text,
        Func<InferenceRequest, CancellationToken, IAsyncEnumerable<string>> infer,
        Func<string, CancellationToken, ValueTask> onText,
        CancellationToken cancellationToken = default)
    {
        ValidateTurnId(turnId);
        ArgumentNullException.ThrowIfNull(infer);
        ArgumentNullException.ThrowIfNull(onText);
        return StreamCoreAsync(id, turnId, instructions, text, infer, static chunk => chunk ?? "",
            onText, null, null, cancellationToken);
    }

    private Task<ConversationTurnResult> StreamCoreAsync<T>(string id, Guid turnId, string instructions, string text,
        Func<InferenceRequest, CancellationToken, IAsyncEnumerable<T>> infer,
        Func<T, string?> readText, Func<string, CancellationToken, ValueTask> onText,
        Func<T, CancellationToken, ValueTask>? onNonText,
        Func<string, CancellationToken, ValueTask<string?>>? finalizeReply, CancellationToken cancellationToken,
        Func<bool>? isIncomplete = null)
    {
        return ExecuteAsync(id, turnId, text, StreamAsync, cancellationToken, isIncomplete);

        async ValueTask<string?> StreamAsync(ConversationTurn[] turns, CancellationToken token)
        {
            var request = PrepareRequest(instructions, turns, text);
            var filter = new ThinkBlockFilter();
            var output = new StringBuilder();
            var start = ConversationTelemetry.Start(ConversationTelemetry.Inference);
            var firstText = ConversationTelemetry.Start(ConversationTelemetry.FirstText);
            try
            {
                await foreach (var chunk in infer(request, token).WithCancellation(token).ConfigureAwait(false))
                {
                    token.ThrowIfCancellationRequested();
                    if (readText(chunk) is { } fragment)
                        await ReportAsync(filter.Process(fragment)).ConfigureAwait(false);
                    else if (onNonText is not null)
                        await onNonText(chunk, token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                }
                token.ThrowIfCancellationRequested();
                await ReportAsync(filter.Complete()).ConfigureAwait(false);
                ConversationTelemetry.Record(ConversationTelemetry.Inference, start,
                    token.IsCancellationRequested ? "cancelled" : "completed");
            }
            catch (Exception error)
            {
                ConversationTelemetry.Record(ConversationTelemetry.Inference, start,
                    ConversationTelemetry.FailureOutcome(error, token));
                throw;
            }
            var reply = output.ToString().Trim();
            if (finalizeReply is not null)
            {
                token.ThrowIfCancellationRequested();
                reply = (await finalizeReply(reply, token).ConfigureAwait(false))?.Trim() ?? "";
            }
            return reply.Length > 0 ? reply : null;

            async ValueTask ReportAsync(string delta)
            {
                if (delta.Length == 0) return;
                ConversationTelemetry.Record(ConversationTelemetry.FirstText, firstText, "visible");
                firstText = null;
                output.Append(delta);
                await onText(delta, token).ConfigureAwait(false);
            }
        }
    }
}
