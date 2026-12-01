namespace Sufficit.AI.Harness.Tests;

public sealed class UnconfirmedCommitTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Lookup_reports_only_observed_persistence_without_retrying_the_turn(bool commits, bool cancelAtSave)
    {
        using var cancellation = new CancellationTokenSource();
        var storage = new UnconfirmedCommitStorage(commits, cancelAtSave ? cancellation.Cancel : null);
        var runtime = new ConversationRuntime(storage, new() { PreventConcurrentDuplicateTurns = true });
        var turnId = Guid.NewGuid();
        var calls = 0;

        var result = await runtime.RunTurnAsync("garden", turnId, "", "input", (_, _) =>
        {
            calls++;
            return ValueTask.FromResult<string?>("reply");
        }, cancellationToken: cancellation.Token);

        Assert.Equal(new ConversationTurnResult(turnId, ConversationTurnStatus.CommitUnconfirmed), result);

        var expected = commits
            ? new ConversationTurnLookupResult(turnId, ConversationTurnLookupStatus.Completed, "reply")
            : new ConversationTurnLookupResult(turnId, ConversationTurnLookupStatus.Unknown);
        Assert.Equal(expected, await runtime.LookupTurnAsync("garden", turnId));
        Assert.Equal(expected, await new ConversationRuntime(storage).LookupTurnAsync("garden", turnId));
        Assert.Equal(1, calls);
        Assert.Equal(1, storage.SaveAttempts);
    }

    [Fact]
    public async Task Legacy_submit_propagates_the_original_storage_exception()
    {
        var storage = new UnconfirmedCommitStorage(commits: false);
        var runtime = new ConversationRuntime(storage);

        Assert.Same(storage.Failure, await Assert.ThrowsAsync<ConversationCommitUnconfirmedException>(() =>
            runtime.SubmitAsync("garden", "", "input", (_, _) => ValueTask.FromResult<string?>("reply"))));
        Assert.Equal(1, storage.SaveAttempts);
    }

    [Fact]
    public async Task Inference_errors_are_not_reported_as_unconfirmed_commits()
    {
        var storage = new UnconfirmedCommitStorage(commits: false);
        var runtime = new ConversationRuntime(storage);

        Assert.Same(storage.Failure, await Assert.ThrowsAsync<ConversationCommitUnconfirmedException>(() =>
            runtime.RunTurnAsync("garden", Guid.NewGuid(), "", "input", (_, _) => throw storage.Failure)));
        Assert.Equal(0, storage.SaveAttempts);
    }
}
