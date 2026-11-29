using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Sufficit.AI.Harness;

/// <summary>Meter for local conversation diagnostics. Measurements contain no conversation data.</summary>
public static class ConversationTelemetry
{
    public const string MeterName = "Sufficit.AI.Harness";
    private static readonly Meter Meter = new(MeterName);
    internal static readonly Histogram<double> History = Meter.CreateHistogram<double>("harness.history.prepare.duration", "ms");
    internal static readonly Histogram<int> HistoryTurns = Meter.CreateHistogram<int>("harness.history.prepared.turns", "{turn}");
    internal static readonly Histogram<double> Inference = Meter.CreateHistogram<double>("harness.inference.duration", "ms");
    internal static readonly Histogram<double> FirstText = Meter.CreateHistogram<double>("harness.inference.first_visible_text", "ms");
    internal static readonly Histogram<double> Save = Meter.CreateHistogram<double>("harness.storage.save.duration", "ms");
    internal static readonly Counter<long> Turns = Meter.CreateCounter<long>("harness.turns", "{turn}");

    internal static long? Start(Instrument instrument) => instrument.Enabled ? Stopwatch.GetTimestamp() : null;

    internal static void Record(Histogram<double> instrument, long? start, string outcome)
    {
        if (start is not { } timestamp) return;
        try { instrument.Record(Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds, new KeyValuePair<string, object?>("outcome", outcome)); }
        catch (Exception) { /* Diagnostics must not interrupt the turn. */ }
    }

    internal static void RecordHistoryTurns(int count)
    {
        if (!HistoryTurns.Enabled) return;
        try { HistoryTurns.Record(count); }
        catch (Exception) { /* Diagnostics must not interrupt the turn. */ }
    }

    internal static void RecordTurn(string outcome)
    {
        if (!Turns.Enabled) return;
        try { Turns.Add(1, new KeyValuePair<string, object?>("outcome", outcome)); }
        catch (Exception) { /* Diagnostics must not interrupt the turn. */ }
    }

    internal static string FailureOutcome(Exception error, CancellationToken token) =>
        error is OperationCanceledException && token.IsCancellationRequested ? "cancelled" : "error";
}
