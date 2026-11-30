using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Sufficit.AI.Harness.Tests;

public sealed class SharedTurnAcceptanceTests
{
    [Fact]
    public async Task CancellationAfterVisibleTextLeavesNoCommittedTurn()
    {
        using var fixture = Load();
        var scenario = fixture.RootElement.GetProperty("cancelAfterFirstText");
        var firstText = scenario.GetProperty("firstText").GetString()!;
        var lateText = scenario.GetProperty("lateText").GetString()!;
        using var stop = new CancellationTokenSource();
        var runtime = new ConversationRuntime(new MemoryStorage());
        var seen = new List<string>();
        var result = await runtime.StreamEventsTurnAsync("garden", Guid.NewGuid(), "",
            scenario.GetProperty("input").GetString()!, (_, ct) => WaitAfterFirstText(ct), (item, _) =>
            {
                seen.Add(Assert.IsType<ModelTextDelta>(item).Text);
                stop.Cancel();
                return ValueTask.CompletedTask;
            }, cancellationToken: stop.Token);

        Assert.Equal(ConversationTurnStatus.Cancelled, result.Status);
        Assert.Equal(firstText, Assert.Single(seen));
        Assert.Empty(await runtime.HistoryAsync("garden"));

        async IAsyncEnumerable<ModelResponseEvent> WaitAfterFirstText([EnumeratorCancellation] CancellationToken ct)
        {
            yield return new ModelTextDelta(firstText);
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            yield return new ModelTextDelta(lateText);
        }
    }

    [Fact]
    public async Task RejectedProposalDoesNotCommitAndCommittedResultCanBeReadAgain()
    {
        using var fixture = Load();
        var invalid = fixture.RootElement.GetProperty("rejectToolWithoutMutation");
        var valid = fixture.RootElement.GetProperty("replayAfterLostReceipt");
        var runtime = new ConversationRuntime(new MemoryStorage());
        var rejectedCall = new ModelToolCall("garden_adjust", invalid.GetProperty("amount").GetRawText(), "rejected-edit");
        var rejected = await runtime.StreamEventsTurnAsync("garden", Guid.NewGuid(), "",
            invalid.GetProperty("input").GetString()!, (_, _) => EmitCall(), (item, _) =>
            {
                Assert.Same(rejectedCall, item);
                return ValueTask.CompletedTask;
            }, (_, _) => ValueTask.FromResult<string?>(null));

        Assert.Equal(ConversationTurnStatus.RecoverableFailure, rejected.Status);
        Assert.Empty(await runtime.HistoryAsync("garden"));

        var id = Guid.NewGuid();
        var input = valid.GetProperty("input").GetString()!;
        var reply = valid.GetProperty("confirmed").GetInt32().ToString(CultureInfo.InvariantCulture);
        _ = await runtime.RunTurnAsync("garden", id, "", input, (_, _) => ValueTask.FromResult<string?>(reply));
        var replay = await runtime.RunTurnAsync("garden", id, "", input,
            (_, _) => throw new InvalidOperationException("Replay requested inference."));

        Assert.Equal(reply, replay.Reply);
        Assert.Equal(reply, Assert.Single(await runtime.HistoryAsync("garden")).Assistant);

        async IAsyncEnumerable<ModelResponseEvent> EmitCall()
        {
            await Task.Yield();
            yield return rejectedCall;
        }
    }

    private static JsonDocument Load() => JsonDocument.Parse(File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "turn-acceptance.v1.json")));
}
