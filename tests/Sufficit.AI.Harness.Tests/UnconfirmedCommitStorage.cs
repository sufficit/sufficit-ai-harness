namespace Sufficit.AI.Harness.Tests;

internal sealed class UnconfirmedCommitStorage(bool commits, Action? onSave = null) : IConversationStorage
{
    private readonly MemoryStorage _storage = new();
    public int SaveAttempts { get; private set; }
    public ConversationCommitUnconfirmedException Failure { get; } = new(new TimeoutException());

    public ValueTask<ConversationSnapshot?> LoadAsync(string id, CancellationToken cancellationToken) =>
        _storage.LoadAsync(id, cancellationToken);

    public async ValueTask<bool> TrySaveAsync(string id, ConversationSnapshot next, CancellationToken cancellationToken)
    {
        SaveAttempts++;
        if (commits) await _storage.TrySaveAsync(id, next, cancellationToken);
        onSave?.Invoke();
        throw Failure;
    }
}
