using Xunit;

namespace Sufficit.AI.Harness.Tests;

public sealed class ContextHistoryTests
{
    [Fact]
    public void Prepare_WithoutPolicy_KeepsHistoryAndReportsCounts()
    {
        string[] history = ["old", "recent"];
        var events = new List<HistoryPrepared>();

        var prepared = ContextHistory.Prepare(history, ContextPreparationReason.BeforeInference,
            onPrepared: events.Add);

        Assert.Same(history, prepared);
        Assert.Equal(new(ContextPreparationReason.BeforeInference, 2, 2), Assert.Single(events));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Prepare_ProjectsReadOnlySuffix_WithoutMutatingSource(int remove)
    {
        string[] history = ["old", "recent"];
        var events = new List<HistoryPrepared>();

        var prepared = ContextHistory.Prepare(history, ContextPreparationReason.ContextOverflow, (items, reason) =>
        {
            Assert.Equal(ContextPreparationReason.ContextOverflow, reason);
            Assert.Equal(history, items);
            Assert.True(Assert.IsAssignableFrom<IList<string>>(items).IsReadOnly);
            return remove;
        }, events.Add);

        Assert.Equal(history.Skip(remove), prepared);
        Assert.Equal(["old", "recent"], history);
        var preparation = Assert.Single(events);
        Assert.Equal(new(ContextPreparationReason.ContextOverflow, 2, 2 - remove), preparation);
        Assert.Equal(remove, preparation.RemovedItems);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void Prepare_RejectsOutOfBoundsPolicyCounts(int remove)
    {
        var events = new List<HistoryPrepared>();

        Assert.Throws<InvalidOperationException>(() => ContextHistory.Prepare(
            new[] { "turn" }, ContextPreparationReason.BeforeInference, (_, _) => remove, events.Add));

        Assert.Empty(events);
    }

    [Fact]
    public void Prepare_ContinuesNotifyingObserversAfterOneThrows()
    {
        var events = new List<HistoryPrepared>();
        Action<HistoryPrepared> observers = _ => throw new InvalidOperationException("Observer failed.");
        observers += events.Add;

        var prepared = ContextHistory.Prepare(new[] { "old", "recent" }, ContextPreparationReason.ContextOverflow,
            (_, _) => 1, observers);

        Assert.Equal("recent", Assert.Single(prepared));
        Assert.Equal(new(ContextPreparationReason.ContextOverflow, 2, 1), Assert.Single(events));
    }

    [Fact]
    public void Prepare_PropagatesPolicyFailureWithoutNotifyingObservers()
    {
        var failure = new InvalidOperationException("Policy failed.");
        var events = new List<HistoryPrepared>();

        var thrown = Assert.Throws<InvalidOperationException>(() => ContextHistory.Prepare(
            new[] { "turn" }, ContextPreparationReason.BeforeInference, (_, _) => throw failure, events.Add));

        Assert.Same(failure, thrown);
        Assert.Empty(events);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Runtime_PreparesOnlyReplayHistory_AndCommitsDespiteObserverFailure(bool stream, bool observerThrows)
    {
        var events = new List<HistoryPrepared>();
        var runtime = new ConversationRuntime(new MemoryStorage(), new ConversationOptions(MaxReplayCharacters: 30)
        {
            PrepareHistory = (history, _) => history.Count - 1,
            OnHistoryPrepared = preparation =>
            {
                events.Add(preparation);
                if (observerThrows) throw new InvalidOperationException("Observer failed.");
            },
        });
        await runtime.RecordTurnAsync("session", Guid.NewGuid(), new string('x', 40), "over budget");
        await runtime.RecordTurnAsync("session", Guid.NewGuid(), "old", "answer");
        await runtime.RecordTurnAsync("session", Guid.NewGuid(), "recent", "answer");

        var id = Guid.NewGuid();
        var result = stream
            ? await runtime.StreamTurnAsync("session", id, "instructions", "current",
                (request, _) => ReadReplyAsync(Inspect(request)), (_, _) => ValueTask.CompletedTask)
            : await runtime.RunTurnAsync("session", id, "instructions", "current",
                (request, _) => ValueTask.FromResult<string?>(Inspect(request)));

        Assert.Equal(ConversationTurnStatus.Completed, result.Status);
        Assert.Equal(new(ContextPreparationReason.BeforeInference, 2, 1), Assert.Single(events));
        var transcript = await runtime.HistoryAsync("session");
        Assert.Equal([new string('x', 40), "old", "recent", "current"], transcript.Select(turn => turn.User));
        Assert.Equal("reply", transcript[^1].Assistant);

        static string Inspect(InferenceRequest request)
        {
            Assert.Equal("instructions", request.Instructions);
            Assert.Equal("current", request.User);
            Assert.Equal("recent", Assert.Single(request.History).User);
            return "reply";
        }

        static async IAsyncEnumerable<string> ReadReplyAsync(string reply)
        {
            await Task.Yield();
            yield return reply;
        }
    }
}
