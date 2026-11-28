namespace Sufficit.AI.Harness;

public sealed record ConversationTurn(string User, string Assistant);
public sealed record InferenceRequest(string Instructions, IReadOnlyList<ConversationTurn> History, string User);

/// <summary>Storage owns concurrency across hosts. Load returns a revision and the completed turns.</summary>
public sealed record ConversationSnapshot(int Revision, ConversationTurn[] Turns);

public interface IConversationStorage
{
    ValueTask<ConversationSnapshot?> LoadAsync(string id, CancellationToken cancellationToken);

    /// <summary>Write only if the current revision matches. A missing conversation has revision zero.</summary>
    ValueTask<bool> TrySaveAsync(string id, ConversationSnapshot next, CancellationToken cancellationToken);
}

public sealed class ConversationChangedException()
    : InvalidOperationException("Another turn was committed in this conversation.");

/// <summary>Runs a turn in process. The host supplies the model and stores completed turns.</summary>
public sealed class ConversationRuntime(IConversationStorage storage)
{
    private const int MaxRetainedTurns = 24;
    private const int MaxReplayCharacters = 2400;

    public async Task<string> SubmitAsync(string id, string instructions, string text,
        Func<InferenceRequest, CancellationToken, ValueTask<string?>> infer,
        Func<string, CancellationToken, ValueTask<string>>? interpret = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentNullException.ThrowIfNull(infer);

        var previous = await storage.LoadAsync(id, cancellationToken).ConfigureAwait(false) ?? new(0, []);
        var request = new InferenceRequest(instructions, RecentTurns(previous.Turns), text);
        var answer = ThinkBlockFilter.Strip(await infer(request, cancellationToken).ConfigureAwait(false)).Trim();
        cancellationToken.ThrowIfCancellationRequested();
        if (answer.Length == 0) throw new InvalidOperationException("The inference backend returned an empty response.");

        if (interpret is not null)
            answer = await interpret(answer, cancellationToken).ConfigureAwait(false);
        var retained = previous.Turns.TakeLast(MaxRetainedTurns - 1).Append(new(text, answer)).ToArray();
        var next = new ConversationSnapshot(checked(previous.Revision + 1), retained);
        cancellationToken.ThrowIfCancellationRequested();
        if (!await storage.TrySaveAsync(id, next, cancellationToken).ConfigureAwait(false))
            throw new ConversationChangedException();
        return answer;
    }

    private static ArraySegment<ConversationTurn> RecentTurns(ConversationTurn[] turns)
    {
        var first = turns.Length;
        var budget = new ReplayBudget(MaxRetainedTurns, MaxReplayCharacters);
        while (first > 0)
        {
            var candidate = turns[first - 1];
            if (!budget.TryInclude(candidate.User.Length + candidate.Assistant.Length)) break;
            first--;
        }
        return new ArraySegment<ConversationTurn>(turns, first, turns.Length - first);
    }
}
