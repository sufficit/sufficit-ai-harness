namespace Sufficit.AI.Harness.Tests;

public sealed class ConcurrentTurnTests
{
    [Fact]
    public async Task Overlapping_submission_returns_in_progress_then_replays_the_only_commit()
    {
        var storage = new MemoryStorage();
        var runtime = CreateRuntime(storage);
        var turnId = Guid.NewGuid();
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = runtime.RunTurnAsync("garden", turnId, "", "input", (_, _) => new(pending.Task));
        try
        {
            var loadsBeforeDuplicates = storage.LoadCount;
            var duplicate = await ResubmitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(new ConversationTurnResult(turnId, ConversationTurnStatus.InProgress), duplicate);

            var error = await Assert.ThrowsAsync<ArgumentException>(() =>
                runtime.RecordTurnAsync("garden", turnId, "different", "prepared"));
            Assert.Equal("text", error.ParamName);
            Assert.Equal(ConversationTurnStatus.InProgress, (await ResubmitAsync()).Status);
            Assert.Equal(loadsBeforeDuplicates, storage.LoadCount);

            var independent = await runtime.RecordTurnAsync("house", turnId, "another input", "prepared")
                .WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(ConversationTurnStatus.Completed, independent.Status);
            Assert.Null(await storage.LoadAsync("garden", default));
        }
        finally
        {
            pending.SetResult("original");
            await first;
        }

        Assert.Equal(new ConversationTurnResult(turnId, ConversationTurnStatus.Completed, "original"), await first);
        Assert.Equal(new ConversationTurnResult(turnId, ConversationTurnStatus.Completed, "original")
        {
            WasReplayed = true,
        }, await ResubmitAsync());
        var snapshot = (await storage.LoadAsync("garden", default))!;
        Assert.Equal(1, snapshot.Revision);
        Assert.Single(snapshot.Turns);

        Task<ConversationTurnResult> ResubmitAsync() =>
            runtime.StreamEventsTurnAsync("garden", turnId, "", "input",
                (_, _) => throw new InvalidOperationException("Duplicate reached the model."),
                (_, _) => throw new InvalidOperationException("Duplicate delivered an event."),
                (_, _) => throw new InvalidOperationException("Duplicate reached the finalizer."));
    }

    [Fact]
    public async Task Caller_cancellation_releases_the_turn_for_retry()
    {
        var runtime = CreateRuntime(new MemoryStorage());
        var turnId = Guid.NewGuid();
        using var cancel = new CancellationTokenSource();
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = runtime.RunTurnAsync("garden", turnId, "", "input",
            (_, token) => new(pending.Task.WaitAsync(token)), cancellationToken: cancel.Token);

        cancel.Cancel();
        Assert.Equal(ConversationTurnStatus.Cancelled, (await first.WaitAsync(TimeSpan.FromSeconds(5))).Status);
        Assert.Equal(new ConversationTurnResult(turnId, ConversationTurnStatus.Completed, "retry"),
            await runtime.RecordTurnAsync("garden", turnId, "input", "retry"));
    }

    [Fact]
    public async Task An_inference_exception_releases_the_turn_for_retry()
    {
        var runtime = CreateRuntime(new MemoryStorage());
        var turnId = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runtime.RunTurnAsync("garden", turnId, "", "input",
                (_, _) => throw new InvalidOperationException("Model failed.")));

        Assert.Equal(new ConversationTurnResult(turnId, ConversationTurnStatus.Completed, "retry"),
            await runtime.RecordTurnAsync("garden", turnId, "input", "retry"));
    }

    private static ConversationRuntime CreateRuntime(MemoryStorage storage) =>
        new(storage, new() { PreventConcurrentDuplicateTurns = true });
}
