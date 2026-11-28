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
