using System.Text.Json;

namespace Sufficit.AI.Harness.Tests;

public sealed class TurnReplayRetentionTests
{
    [Fact]
    public async Task Evicted_turn_replays_after_snapshot_round_trip_without_a_write()
    {
        var storage = new MemoryStorage();
        var clock = new ReplayTestClock();
        var runtime = new ConversationRuntime(storage, Options(), clock);
        var id = Guid.NewGuid();
        await runtime.RecordTurnAsync("garden", id, "first", "original");
        await RecordNextAsync(runtime, "second");
        await RecordNextAsync(runtime, "third");
        var saved = (await storage.LoadAsync("garden", default))!;
        Assert.Equal(3, saved.Revision);
        Assert.Equal(["second", "third"], saved.Turns.Select(x => x.User));

        var restored = new MemoryStorage();
        // Seed a different storage instance to verify JSON persistence, including an evicted reply.
        var roundTrip = JsonSerializer.Deserialize<ConversationSnapshot>(JsonSerializer.Serialize(saved))!;
        for (var i = 1; i < saved.Revision; i++)
            Assert.True(await restored.TrySaveAsync("garden", new(i, []), default));
        Assert.True(await restored.TrySaveAsync("garden", roundTrip, default));
        var reloaded = new ConversationRuntime(restored, Options(), clock);
        var result = await reloaded.StreamEventsTurnAsync("garden", id, "", "first",
            (_, _) => throw new InvalidOperationException("Replayed provider."),
            (_, _) => throw new InvalidOperationException("Replayed observer."),
            (_, _) => throw new InvalidOperationException("Replayed finalizer."));
        Assert.Equal(new ConversationTurnResult(id, ConversationTurnStatus.Completed, "original") { WasReplayed = true }, result);
        Assert.Same(roundTrip, await restored.LoadAsync("garden", default));
        await Assert.ThrowsAsync<ArgumentException>(() => reloaded.RunTurnAsync("garden", id, "", "different",
            (_, _) => throw new InvalidOperationException("Conflicting input reached inference.")));
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(2, false)]
    public async Task Time_and_entry_count_bound_replay(int maxEntries, bool expire)
    {
        var storage = new MemoryStorage();
        var clock = new ReplayTestClock();
        var runtime = new ConversationRuntime(storage, Options(maxEntries), clock);
        var id = Guid.NewGuid();
        await runtime.RecordTurnAsync("garden", id, "first", "original");
        clock.Advance(TimeSpan.FromMinutes(1));
        await RecordNextAsync(runtime, "second");
        await RecordNextAsync(runtime, "third");
        Assert.Equal(Math.Min(3, maxEntries), (await storage.LoadAsync("garden", default))!.ReplayEntries!.Length);

        if (expire) clock.Advance(TimeSpan.FromMinutes(9));
        var result = await runtime.RunTurnAsync("garden", id, "", "first", (request, _) =>
        {
            Assert.Equal(["second", "third"], request.History.Select(turn => turn.User));
            return ValueTask.FromResult<string?>("new reply");
        });
        Assert.False(result.WasReplayed);
        Assert.Equal("new reply", result.Reply);
        Assert.Single((await storage.LoadAsync("garden", default))!.ReplayEntries!, entry => entry.TurnId == id);
    }

    [Fact]
    public async Task Concurrent_loser_recovers_winner_even_if_the_winner_leaves_history()
    {
        var storage = new MemoryStorage();
        var runtime = new ConversationRuntime(storage, Options(), new ReplayTestClock());
        var id = Guid.NewGuid();
        var reply = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = runtime.RunTurnAsync("garden", id, "", "first", (_, _) => new(reply.Task));
        await runtime.RecordTurnAsync("garden", id, "first", "winner");
        await RecordNextAsync(runtime, "second");
        await RecordNextAsync(runtime, "third");
        reply.SetResult("loser");
        var result = await late;

        Assert.True(result.WasReplayed);
        Assert.Equal("winner", result.Reply);
        Assert.Equal(3, (await storage.LoadAsync("garden", default))!.Revision);
    }

    [Fact]
    public async Task Expiry_keeps_existing_replay_for_turns_still_in_the_transcript()
    {
        var clock = new ReplayTestClock();
        var runtime = new ConversationRuntime(new MemoryStorage(), Options(), clock);
        var id = Guid.NewGuid();
        await runtime.RecordTurnAsync("garden", id, "first", "original");
        clock.Advance(TimeSpan.FromMinutes(10));

        var result = await runtime.RunTurnAsync("garden", id, "", "first",
            (_, _) => throw new InvalidOperationException("Retained turn reached inference."));

        Assert.True(result.WasReplayed);
        Assert.Equal("original", result.Reply);
    }

    [Fact]
    public async Task Existing_default_writes_no_replay_entries()
    {
        var storage = new MemoryStorage();
        await RecordNextAsync(new ConversationRuntime(storage), "first");
        var snapshot = (await storage.LoadAsync("garden", default))!;
        Assert.Null(snapshot.ReplayEntries);
        Assert.DoesNotContain("ReplayEntries", JsonSerializer.Serialize(snapshot), StringComparison.Ordinal);
    }

    private static ConversationOptions Options(int maxEntries = 4) => new(MaxRetainedTurns: 2)
    {
        ReplayRetention = new(TimeSpan.FromMinutes(10), maxEntries),
    };

    private static Task<ConversationTurnResult> RecordNextAsync(ConversationRuntime runtime, string input) =>
        runtime.RecordTurnAsync("garden", Guid.NewGuid(), input, "reply");
}
