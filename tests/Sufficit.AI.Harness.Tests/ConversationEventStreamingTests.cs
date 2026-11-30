namespace Sufficit.AI.Harness.Tests;

public sealed class ConversationEventStreamingTests
{
    [Fact]
    public async Task Filtered_text_and_raw_calls_arrive_in_order_and_are_not_replayed()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        var turnId = Guid.NewGuid();
        var events = new List<ModelResponseEvent>();
        var call = new ModelToolCall("describe", "{unfinished", "test-call");
        var provider = new ModelResponseEvent[] { new ModelTextDelta("<thi"),
            new ModelTextDelta("nk>private</think>Visible"), call, new ModelTextDelta(" answer") };

        var result = await runtime.StreamEventsTurnAsync("garden", turnId, "", "question",
            (_, _) => Emit(provider), async (item, _) =>
            {
                Assert.Empty(await runtime.HistoryAsync("garden"));
                events.Add(item);
            });

        Assert.Equal(new ModelResponseEvent[] { new ModelTextDelta("Visible"), call, new ModelTextDelta(" answer") }, events);
        Assert.Same(call, events[1]);
        Assert.Equal(new(turnId, ConversationTurnStatus.Completed, "Visible answer"), result);
        Assert.Equal("Visible answer", Assert.Single(await runtime.HistoryAsync("garden")).Assistant);
        var replay = await runtime.StreamEventsTurnAsync("garden", turnId, "", "question",
            (_, _) => throw new InvalidOperationException("Unexpected provider call."),
            (_, _) => throw new InvalidOperationException("Unexpected event."),
            (_, _) => throw new InvalidOperationException("Unexpected finalizer."));
        Assert.Equal(result with { WasReplayed = true }, replay);
    }

    [Fact]
    public async Task Provider_error_reaches_the_observer_and_discards_partial_text()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        var events = new List<ModelResponseEvent>();
        var error = new ModelResponseError("Raw provider failure");
        var failure = await Assert.ThrowsAsync<ModelResponseException>(() => runtime.StreamEventsTurnAsync(
            "garden", Guid.NewGuid(), "", "question",
            (_, _) => Emit(new ModelTextDelta("Partial"), error, new ModelTextDelta("late")),
            (item, _) => { events.Add(item); return ValueTask.CompletedTask; },
            (_, _) => throw new InvalidOperationException("Unexpected finalizer.")));

        Assert.Equal(new ModelResponseEvent[] { new ModelTextDelta("Partial"), error }, events);
        Assert.Same(error, failure.Error);
        Assert.Empty(await runtime.HistoryAsync("garden"));
    }

    [Fact]
    public async Task Cancellation_from_the_observer_discards_the_turn_and_stops_delivery()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        using var cancellation = new CancellationTokenSource();
        var events = new List<ModelResponseEvent>();
        var text = new ModelTextDelta("Partial");
        var result = await runtime.StreamEventsTurnAsync("garden", Guid.NewGuid(), "", "question",
            (_, _) => Emit(text, new ModelToolCall("never", "{}")),
            (item, _) =>
            {
                events.Add(item);
                cancellation.Cancel();
                return ValueTask.CompletedTask;
            }, cancellationToken: cancellation.Token);

        Assert.Equal(ConversationTurnStatus.Cancelled, result.Status);
        Assert.Equal(text, Assert.Single(events));
        Assert.Empty(await runtime.HistoryAsync("garden"));
    }

    [Fact]
    public async Task Tool_only_response_can_be_finalized_as_a_host_reply()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        var calls = new List<ModelToolCall>();
        var result = await runtime.StreamEventsTurnAsync("garden", Guid.NewGuid(), "", "question",
            (_, _) => Emit(new ModelToolCall("describe", "{}")),
            (item, _) =>
            {
                calls.Add(Assert.IsType<ModelToolCall>(item));
                return ValueTask.CompletedTask;
            }, (reply, _) =>
            {
                Assert.Empty(reply);
                return ValueTask.FromResult<string?>(" Proposal ready. ");
            });

        Assert.Equal("describe", Assert.Single(calls).Name);
        Assert.Equal("Proposal ready.", result.Reply);
        Assert.Equal("Proposal ready.", Assert.Single(await runtime.HistoryAsync("garden")).Assistant);
    }

    [Fact]
    public async Task Tool_only_or_host_rejected_replies_remain_uncommitted()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        var empty = await runtime.StreamEventsTurnAsync("garden", Guid.NewGuid(), "", "question",
            (_, _) => Emit(new ModelToolCall("describe", "{}")), (_, _) => ValueTask.CompletedTask);
        var rejected = await runtime.StreamEventsTurnAsync("garden", Guid.NewGuid(), "", "question",
            (_, _) => Emit(new ModelTextDelta("Proposal")), (_, _) => ValueTask.CompletedTask,
            (_, _) => ValueTask.FromResult<string?>(null));
        Assert.Equal(ConversationTurnStatus.RecoverableFailure, empty.Status);
        Assert.Equal(ConversationTurnStatus.RecoverableFailure, rejected.Status);
        Assert.Empty(await runtime.HistoryAsync("garden"));
    }

    private static async IAsyncEnumerable<ModelResponseEvent> Emit(params ModelResponseEvent[] events)
    {
        foreach (var item in events)
        {
            await Task.Yield();
            yield return item;
        }
    }
}
