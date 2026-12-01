namespace Sufficit.AI.Harness;

public sealed partial class ConversationRuntime
{
    private static async ValueTask<string?> MeasureInferenceAsync(InferenceRequest request,
        Func<InferenceRequest, CancellationToken, ValueTask<string?>> infer, CancellationToken token)
    {
        var start = ConversationTelemetry.Start(ConversationTelemetry.Inference);
        try
        {
            var reply = await infer(request, token).ConfigureAwait(false);
            ConversationTelemetry.Record(ConversationTelemetry.Inference, start,
                token.IsCancellationRequested ? "cancelled" : "completed");
            return reply;
        }
        catch (Exception error)
        {
            ConversationTelemetry.Record(ConversationTelemetry.Inference, start,
                ConversationTelemetry.FailureOutcome(error, token));
            throw;
        }
    }

    private async ValueTask<bool> MeasureSaveAsync(string id, ConversationSnapshot snapshot, CancellationToken token)
    {
        var start = ConversationTelemetry.Start(ConversationTelemetry.Save);
        try
        {
            var saved = await _storage.TrySaveAsync(id, snapshot, token).ConfigureAwait(false);
            ConversationTelemetry.Record(ConversationTelemetry.Save, start, saved ? "committed" : "rejected");
            return saved;
        }
        catch (Exception error)
        {
            ConversationTelemetry.Record(ConversationTelemetry.Save, start, error is ConversationCommitUnconfirmedException
                ? "commit_unconfirmed"
                : ConversationTelemetry.FailureOutcome(error, token));
            throw;
        }
    }

    private static ConversationTurnResult Finish(ConversationTurnResult result, string outcome)
    {
        ConversationTelemetry.RecordTurn(outcome);
        return result;
    }
}
