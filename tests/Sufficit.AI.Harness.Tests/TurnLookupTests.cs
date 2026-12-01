namespace Sufficit.AI.Harness.Tests;

public sealed class TurnLookupTests
{
    [Fact]
    public async Task New_runtime_recovers_retained_and_evicted_replies_without_saving()
    {
        var storage = new MemoryStorage();
        var clock = new ReplayTestClock();
        var options = new ConversationOptions(MaxRetainedTurns: 1)
        {
            ReplayRetention = new(TimeSpan.FromMinutes(5), 2),
        };
        var writer = new ConversationRuntime(storage, options, clock);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        await writer.RecordTurnAsync("garden", first, "one", "first reply");
        await writer.RecordTurnAsync("garden", second, "two", "second reply");
        var snapshot = await storage.LoadAsync("garden", default);
        Assert.Equal(second, Assert.Single(snapshot!.Turns).Id);
        var saves = storage.SaveCount;

        var reader = new ConversationRuntime(storage, options, clock);
        Assert.Equal(new ConversationTurnLookupResult(first, ConversationTurnLookupStatus.Completed, "first reply"),
            await reader.LookupTurnAsync("garden", first));
        Assert.Equal(new ConversationTurnLookupResult(second, ConversationTurnLookupStatus.Completed, "second reply"),
            await reader.LookupTurnAsync("garden", second));

        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(new ConversationTurnLookupResult(first, ConversationTurnLookupStatus.Unknown),
            await reader.LookupTurnAsync("garden", first));
        Assert.Equal(ConversationTurnLookupStatus.Completed, (await reader.LookupTurnAsync("garden", second)).Status);
        Assert.Equal(ConversationTurnLookupStatus.Unknown, (await reader.LookupTurnAsync("house", second)).Status);
        Assert.Equal(saves, storage.SaveCount);
        Assert.Same(snapshot, await storage.LoadAsync("garden", default));
    }

    [Fact]
    public async Task Active_turn_is_visible_only_in_the_runtime_tracking_it()
    {
        var storage = new MemoryStorage();
        var options = new ConversationOptions { PreventConcurrentDuplicateTurns = true };
        var runtime = new ConversationRuntime(storage, options);
        var other = new ConversationRuntime(storage, options);
        var turnId = Guid.NewGuid();
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var turn = runtime.RunTurnAsync("garden", turnId, "", "input", (_, _) => new(pending.Task));
        try
        {
            Assert.Equal(new ConversationTurnLookupResult(turnId, ConversationTurnLookupStatus.InProgress),
                await runtime.LookupTurnAsync("garden", turnId));
            Assert.Equal(ConversationTurnLookupStatus.Unknown, (await other.LookupTurnAsync("garden", turnId)).Status);
            Assert.Equal(ConversationTurnLookupStatus.Unknown, (await runtime.LookupTurnAsync("house", turnId)).Status);
            Assert.Equal(0, storage.SaveCount);
        }
        finally
        {
            pending.SetResult("reply");
            await turn;
        }

        Assert.Equal(new ConversationTurnLookupResult(turnId, ConversationTurnLookupStatus.Completed, "reply"),
            await other.LookupTurnAsync("garden", turnId));
        Assert.Equal(1, storage.SaveCount);
    }

    [Fact]
    public async Task Cancellation_and_invalid_ids_are_handled_before_storage()
    {
        var storage = new MemoryStorage();
        var runtime = new ConversationRuntime(storage);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            runtime.LookupTurnAsync("garden", Guid.NewGuid(), cancelled.Token).AsTask());
        await Assert.ThrowsAsync<ArgumentException>(() => runtime.LookupTurnAsync("garden", Guid.Empty).AsTask());
        await Assert.ThrowsAsync<ArgumentException>(() => runtime.LookupTurnAsync(" ", Guid.NewGuid()).AsTask());
        Assert.Equal(0, storage.LoadCount);
        Assert.Equal(0, storage.SaveCount);
    }
}
