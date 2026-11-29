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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Runtime_PreparesOnlyReplayHistory_InBothInferenceModes(bool stream)
    {
        var events = new List<HistoryPrepared>();
        var runtime = new ConversationRuntime(new MemoryStorage(), new ConversationOptions(MaxReplayCharacters: 30)
        {
            PrepareHistory = (history, _) => history.Count - 1,
            OnHistoryPrepared = events.Add,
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
        Assert.Equal([new string('x', 40), "old", "recent", "current"],
            (await runtime.HistoryAsync("session")).Select(turn => turn.User));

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
