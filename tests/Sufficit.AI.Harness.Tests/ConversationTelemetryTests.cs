using System.Diagnostics.Metrics;

namespace Sufficit.AI.Harness.Tests;

public sealed class ConversationTelemetryTests
{
    [Fact]
    public async Task Stream_reports_visible_text_once_and_replay_reports_only_the_turn()
    {
        var measurements = new List<(string Name, string? Outcome, double Value)>();
        using var listener = new MeterListener();
        var scope = new AsyncLocal<bool> { Value = true };
        listener.InstrumentPublished = (instrument, observer) =>
        {
            if (instrument.Meter.Name == ConversationTelemetry.MeterName) observer.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) => Capture(instrument, value, tags));
        listener.SetMeasurementEventCallback<int>((instrument, value, tags, _) => Capture(instrument, value, tags));
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Capture(instrument, value, tags));
        listener.Start();

        var runtime = new ConversationRuntime(new MemoryStorage());
        var id = Guid.NewGuid();
        var result = await runtime.StreamTurnAsync("garden", id, "", "question",
            (_, _) => Chunks(), (_, _) => ValueTask.CompletedTask);
        Assert.Equal("Olá, mundo!", result.Reply);
        Assert.False(result.WasReplayed);
        Assert.Equal(result with { WasReplayed = true }, await runtime.StreamTurnAsync("garden", id, "", "question",
            (_, _) => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException()));

        Assert.Collection(measurements,
            m => Assert.Equal(("harness.history.prepare.duration", "completed"), (m.Name, m.Outcome)),
            m => Assert.Equal(("harness.history.prepared.turns", 0d), (m.Name, m.Value)),
            m => Assert.Equal(("harness.inference.first_visible_text", "visible"), (m.Name, m.Outcome)),
            m => Assert.Equal(("harness.inference.duration", "completed"), (m.Name, m.Outcome)),
            m => Assert.Equal(("harness.storage.save.duration", "committed"), (m.Name, m.Outcome)),
            m => Assert.Equal(("harness.turns", "committed"), (m.Name, m.Outcome)),
            m => Assert.Equal(("harness.turns", "replayed"), (m.Name, m.Outcome)));
        Assert.All(measurements, m => Assert.True(m.Value >= 0));

        void Capture(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            if (scope.Value) measurements.Add((instrument.Name, tags.IsEmpty ? null : (string?)tags[0].Value, value));
        }
    }

    [Fact]
    public async Task Broken_listener_cannot_prevent_a_turn_from_committing()
    {
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, observer) =>
        {
            if (instrument.Meter.Name == ConversationTelemetry.MeterName) observer.EnableMeasurementEvents(instrument);
        };
        var scope = new AsyncLocal<bool> { Value = true };
        listener.SetMeasurementEventCallback<double>((_, _, _, _) => ThrowInScope());
        listener.SetMeasurementEventCallback<int>((_, _, _, _) => ThrowInScope());
        listener.SetMeasurementEventCallback<long>((_, _, _, _) => ThrowInScope());
        listener.Start();

        var runtime = new ConversationRuntime(new MemoryStorage());
        var result = await runtime.RunTurnAsync("garden", Guid.NewGuid(), "", "question",
            (_, _) => ValueTask.FromResult<string?>("reply"));
        Assert.Equal(ConversationTurnStatus.Completed, result.Status);
        Assert.Equal("reply", Assert.Single(await runtime.HistoryAsync("garden")).Assistant);

        void ThrowInScope()
        {
            if (scope.Value) throw new InvalidOperationException();
        }
    }

    private static async IAsyncEnumerable<string> Chunks()
    {
        yield return "<think>hidden</think>";
        await Task.Yield();
        yield return "Olá";
        yield return ", mundo!";
    }
}
