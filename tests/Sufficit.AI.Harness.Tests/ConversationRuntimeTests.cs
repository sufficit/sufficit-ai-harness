using System.Text.Json;
using Sufficit.AI.Harness;

namespace Sufficit.AI.Harness.Tests;

public sealed class ConversationRuntimeTests
{
    [Fact]
    public async Task Reload_replays_only_committed_turns_and_keeps_conversations_separate()
    {
        var storage = new MemoryStorage();
        var runtime = new ConversationRuntime(storage);
        await runtime.SubmitAsync("garden/player/guardian", "persona", "first", (_, _) =>
            ValueTask.FromResult<string?>("<think>hidden</think> visible"));

        runtime = new ConversationRuntime(storage);
        await runtime.SubmitAsync("garden/player/guardian", "persona", "second", (request, _) =>
        {
            Assert.Equal(new("first", "visible"), Assert.Single(request.History));
            Assert.Equal("persona", request.Instructions);
            return ValueTask.FromResult<string?>("remembered");
        });
        await runtime.SubmitAsync("garden/player/other", "persona", "third", (request, _) =>
        {
            Assert.Empty(request.History);
            return ValueTask.FromResult<string?>("new");
        });
    }

    [Fact]
    public async Task A_cancelled_turn_is_not_saved()
    {
        var storage = new MemoryStorage();
        using var cancellation = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ConversationRuntime(storage)
            .SubmitAsync("garden", "persona", "first", (_, _) =>
            {
                cancellation.Cancel();
                return ValueTask.FromResult<string?>("uncommitted");
            }, cancellationToken: cancellation.Token));
        Assert.Null(await storage.LoadAsync("garden", CancellationToken.None));
    }

    [Fact]
    public async Task A_stale_turn_cannot_replace_a_completed_turn()
    {
        var storage = new MemoryStorage();
        var runtime = new ConversationRuntime(storage);
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = runtime.SubmitAsync("garden", "persona", "late", (_, _) => new(pending.Task));
        await runtime.SubmitAsync("garden", "persona", "fast", (_, _) => ValueTask.FromResult<string?>("saved"));
        pending.SetResult("discard");
        await Assert.ThrowsAsync<ConversationChangedException>(() => late);
        var snapshot = await storage.LoadAsync("garden", CancellationToken.None);
        Assert.Equal(new("fast", "saved"), Assert.Single(snapshot!.Turns));
    }

    [Fact]
    public async Task A_prepared_turn_can_be_replayed_without_generating_or_saving_again()
    {
        var storage = new MemoryStorage();
        var id = Guid.NewGuid();
        var recorded = await new ConversationRuntime(storage).RecordTurnAsync("garden", id, "hello", "welcome");
        var runtime = new ConversationRuntime(storage);
        var repeated = await runtime.RunTurnAsync("garden", id, "", "hello",
            (_, _) => throw new InvalidOperationException("Repeated inference"));
        Assert.Equal(new(id, ConversationTurnStatus.Completed, "welcome"), recorded);
        Assert.Equal(recorded, repeated);
        Assert.Equal(id, Assert.Single(await runtime.HistoryAsync("garden")).Id);
        Assert.Equal(1, (await storage.LoadAsync("garden", CancellationToken.None))!.Revision);
    }

    [Fact]
    public async Task Reload_accepts_old_snapshots_and_keeps_replay_and_retention_limits_separate()
    {
        var storage = new MemoryStorage();
        var old = JsonSerializer.Deserialize<ConversationSnapshot>(
            """{"Revision":1,"Turns":[{"User":"old","Assistant":"text"},{"User":"last","Assistant":"line"}]}""");
        await storage.TrySaveAsync("garden", old!, CancellationToken.None);
        var runtime = new ConversationRuntime(storage, new(MaxRetainedTurns: 2, MaxReplayCharacters: 8));
        var id = Guid.NewGuid();
        await runtime.RunTurnAsync("garden", id, "", "new", (request, _) =>
        {
            Assert.Equal(new("last", "line"), Assert.Single(request.History));
            return ValueTask.FromResult<string?>("answer");
        });
        var history = await runtime.HistoryAsync("garden");
        Assert.Equal(new ConversationTurn("last", "line"), history[0]);
        Assert.Equal(new ConversationTurn("new", "answer") { Id = id }, history[1]);
    }

    [Fact]
    public async Task Empty_and_cancelled_turns_report_outcomes_without_writing()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        var id = Guid.NewGuid();
        var failure = await runtime.RunTurnAsync("garden", id, "", "hello",
            (_, _) => ValueTask.FromResult<string?>("<think>hidden</think>"));
        var cancelled = await runtime.RecordTurnAsync("garden", id, "hello", "welcome", new CancellationToken(true));
        Assert.Equal(new(id, ConversationTurnStatus.RecoverableFailure), failure);
        Assert.Equal(new(id, ConversationTurnStatus.Cancelled), cancelled);
        Assert.Empty(await runtime.HistoryAsync("garden"));
    }

    [Theory]
    [InlineData(false, ConversationTurnStatus.Conflict)]
    [InlineData(true, ConversationTurnStatus.Completed)]
    public async Task A_concurrent_write_returns_the_winner_only_for_the_same_turn(
        bool sameId, ConversationTurnStatus outcome)
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        var id = Guid.NewGuid();
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = runtime.RunTurnAsync("garden", id, "", "hello", (_, _) => new(pending.Task));
        await runtime.RecordTurnAsync("garden", sameId ? id : Guid.NewGuid(), "hello", "winner");
        pending.SetResult("late");
        Assert.Equal(new(id, outcome, sameId ? "winner" : null), await late);
        Assert.Equal("winner", Assert.Single(await runtime.HistoryAsync("garden")).Assistant);
    }

    private sealed class MemoryStorage : IConversationStorage
    {
        private readonly Dictionary<string, ConversationSnapshot> _items = [];
        public ValueTask<ConversationSnapshot?> LoadAsync(string id, CancellationToken cancellationToken) =>
            ValueTask.FromResult(_items.GetValueOrDefault(id));

        public ValueTask<bool> TrySaveAsync(string id, ConversationSnapshot next, CancellationToken cancellationToken)
        {
            if ((_items.GetValueOrDefault(id)?.Revision ?? 0) != next.Revision - 1)
                return ValueTask.FromResult(false);
            _items[id] = next;
            return ValueTask.FromResult(true);
        }
    }
}
