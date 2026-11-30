namespace Sufficit.AI.Harness.Tests;

public sealed class ConversationStreamingTests
{
    [Fact]
    public async Task Deltas_are_visible_before_a_single_final_commit()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        var id = Guid.NewGuid();
        var deltas = new List<string>();
        var firstDelta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async IAsyncEnumerable<string> Chunks()
        {
            yield return "<thi";
            yield return "nk>hidden</think>Olá";
            await finish.Task;
            yield return ", mundo!";
        }

        var running = runtime.StreamTurnAsync("garden", id, "", "hello", (_, _) => Chunks(), (delta, _) =>
        {
            deltas.Add(delta);
            firstDelta.TrySetResult();
            return ValueTask.CompletedTask;
        });

        await firstDelta.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("Olá", Assert.Single(deltas));
        Assert.Empty(await runtime.HistoryAsync("garden"));

        finish.SetResult();
        Assert.Equal(new(id, ConversationTurnStatus.Completed, "Olá, mundo!"), await running);
        Assert.Equal(id, Assert.Single(await runtime.HistoryAsync("garden")).Id);
        var replay = await runtime.StreamTurnAsync("garden", id, "", "hello",
            (_, _) => throw new InvalidOperationException("Duplicate inference"),
            (_, _) => throw new InvalidOperationException("Duplicate output"));
        Assert.Equal((await running) with { WasReplayed = true }, replay);
    }

    [Fact]
    public async Task Cancellation_after_a_delta_does_not_commit_a_partial_reply()
    {
        var runtime = new ConversationRuntime(new MemoryStorage());
        using var stop = new CancellationTokenSource();

        async IAsyncEnumerable<string> Chunks()
        {
            yield return "Partial";
            await Task.Yield();
            yield return " discarded";
        }

        var deltas = new List<string>();
        var result = await runtime.StreamTurnAsync("garden", Guid.NewGuid(), "", "hello", (_, _) => Chunks(), (delta, _) =>
        {
            deltas.Add(delta);
            stop.Cancel();
            return ValueTask.CompletedTask;
        }, stop.Token);
        Assert.Equal(ConversationTurnStatus.Cancelled, result.Status);
        Assert.Equal("Partial", Assert.Single(deltas));
        Assert.Empty(await runtime.HistoryAsync("garden"));
    }
}
