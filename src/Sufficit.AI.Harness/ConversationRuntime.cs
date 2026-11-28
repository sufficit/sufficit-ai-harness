namespace Sufficit.AI.Harness;

public sealed record ConversationTurn(string User, string Assistant)
{
    /// <summary>Older snapshots and turns from SubmitAsync may omit the ID.</summary>
    public Guid? Id { get; init; }
}

public sealed record InferenceRequest(string Instructions, IReadOnlyList<ConversationTurn> History, string User);

/// <summary>Storage owns concurrency across hosts. Load returns a revision and the completed turns.</summary>
public sealed record ConversationSnapshot(int Revision, ConversationTurn[] Turns);

public interface IConversationStorage
{
    ValueTask<ConversationSnapshot?> LoadAsync(string id, CancellationToken cancellationToken);

    /// <summary>Write only if the current revision equals next.Revision minus one. A missing conversation has revision zero.</summary>
    ValueTask<bool> TrySaveAsync(string id, ConversationSnapshot next, CancellationToken cancellationToken);
}

public sealed class ConversationChangedException()
    : InvalidOperationException("Another turn was committed in this conversation.");

public enum ConversationTurnStatus
{
    Completed,
    Cancelled,
    RecoverableFailure,
    Conflict
}

public sealed record ConversationTurnResult(Guid TurnId, ConversationTurnStatus Status, string? Reply = null);

public sealed record ConversationOptions(int MaxRetainedTurns = 24, int MaxReplayCharacters = 2400);

/// <summary>Runs a turn in process. The host supplies the model and stores completed turns.</summary>
public sealed class ConversationRuntime
{
    private readonly IConversationStorage _storage;
    private readonly ConversationOptions _options;

    public ConversationRuntime(IConversationStorage storage) : this(storage, new()) { }

    public ConversationRuntime(IConversationStorage storage, ConversationOptions options)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.MaxRetainedTurns);
        ArgumentOutOfRangeException.ThrowIfNegative(options.MaxReplayCharacters);
        _storage = storage;
        _options = options;
    }

    public async Task<string> SubmitAsync(string id, string instructions, string text,
        Func<InferenceRequest, CancellationToken, ValueTask<string?>> infer,
        Func<string, CancellationToken, ValueTask<string>>? interpret = null,
        CancellationToken cancellationToken = default)
    {
        var result = await ExecuteAsync(id, Guid.Empty, text, Generate(instructions, text, infer, interpret), cancellationToken)
            .ConfigureAwait(false);
        return result.Status switch
        {
            ConversationTurnStatus.Completed => result.Reply!,
            ConversationTurnStatus.Cancelled => throw new OperationCanceledException(cancellationToken),
            ConversationTurnStatus.Conflict => throw new ConversationChangedException(),
            _ => throw new InvalidOperationException("The inference backend returned an empty response.")
        };
    }

    /// <summary>Runs inference and saves the result using a host-supplied ID.</summary>
    public Task<ConversationTurnResult> RunTurnAsync(string id, Guid turnId, string instructions, string text,
        Func<InferenceRequest, CancellationToken, ValueTask<string?>> infer,
        Func<string, CancellationToken, ValueTask<string>>? interpret = null,
        CancellationToken cancellationToken = default)
    {
        ValidateTurnId(turnId);
        return ExecuteAsync(id, turnId, text, Generate(instructions, text, infer, interpret), cancellationToken);
    }

    /// <summary>Saves a prepared reply using the same revision check as model turns.</summary>
    public Task<ConversationTurnResult> RecordTurnAsync(string id, Guid turnId, string text, string reply,
        CancellationToken cancellationToken = default)
    {
        ValidateTurnId(turnId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reply);
        return ExecuteAsync(id, turnId, text, (_, _) => ValueTask.FromResult<string?>(reply), cancellationToken);
    }

    /// <summary>Loads the full retained transcript in chronological order.</summary>
    public async ValueTask<ConversationTurn[]> HistoryAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return (await _storage.LoadAsync(id, cancellationToken).ConfigureAwait(false))?.Turns ?? [];
    }

    private async Task<ConversationTurnResult> ExecuteAsync(string id, Guid turnId, string text,
        Func<ConversationTurn[], CancellationToken, ValueTask<string?>> reply, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        try
        {
            token.ThrowIfCancellationRequested();
            var previous = await _storage.LoadAsync(id, token).ConfigureAwait(false) ?? new(0, []);
            token.ThrowIfCancellationRequested();
            if (FindRecorded(previous, turnId, text) is { } recorded)
                return new(turnId, ConversationTurnStatus.Completed, recorded.Assistant);

            var answer = await reply(previous.Turns, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (answer is null)
                return new(turnId, ConversationTurnStatus.RecoverableFailure);

            var turn = new ConversationTurn(text, answer) { Id = turnId == Guid.Empty ? null : turnId };
            var retained = previous.Turns.TakeLast(_options.MaxRetainedTurns - 1).Append(turn).ToArray();
            var next = new ConversationSnapshot(checked(previous.Revision + 1), retained);
            if (await _storage.TrySaveAsync(id, next, token).ConfigureAwait(false))
                return new(turnId, ConversationTurnStatus.Completed, answer);

            if (turnId != Guid.Empty &&
                FindRecorded(await _storage.LoadAsync(id, token).ConfigureAwait(false), turnId, text) is { } winner)
                return new(turnId, ConversationTurnStatus.Completed, winner.Assistant);
            return new(turnId, ConversationTurnStatus.Conflict);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return new(turnId, ConversationTurnStatus.Cancelled);
        }
    }

    private Func<ConversationTurn[], CancellationToken, ValueTask<string?>> Generate(string instructions, string text,
        Func<InferenceRequest, CancellationToken, ValueTask<string?>> infer,
        Func<string, CancellationToken, ValueTask<string>>? interpret)
    {
        ArgumentNullException.ThrowIfNull(infer);
        return async (turns, token) =>
        {
            var request = new InferenceRequest(instructions, RecentTurns(turns), text);
            var answer = ThinkBlockFilter.Strip(await infer(request, token).ConfigureAwait(false)).Trim();
            token.ThrowIfCancellationRequested();
            if (answer.Length == 0) return null;
            return interpret is null ? answer : await interpret(answer, token).ConfigureAwait(false);
        };
    }

    private ArraySegment<ConversationTurn> RecentTurns(ConversationTurn[] turns)
    {
        var first = turns.Length;
        var budget = new ReplayBudget(_options.MaxRetainedTurns, _options.MaxReplayCharacters);
        while (first > 0)
        {
            var candidate = turns[first - 1];
            if (!budget.TryInclude(candidate.User.Length + candidate.Assistant.Length)) break;
            first--;
        }
        return new ArraySegment<ConversationTurn>(turns, first, turns.Length - first);
    }

    private static void ValidateTurnId(Guid turnId)
    {
        if (turnId == Guid.Empty) throw new ArgumentException("A turn ID is required.", nameof(turnId));
    }

    private static ConversationTurn? FindRecorded(ConversationSnapshot? snapshot, Guid turnId, string text)
    {
        if (turnId == Guid.Empty || snapshot?.Turns.FirstOrDefault(turn => turn.Id == turnId) is not { } turn)
            return null;
        if (!string.Equals(turn.User, text, StringComparison.Ordinal))
            throw new ArgumentException("The turn ID already belongs to different input.", nameof(turnId));
        return turn;
    }
}
