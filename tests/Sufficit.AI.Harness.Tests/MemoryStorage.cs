namespace Sufficit.AI.Harness.Tests;

internal sealed class MemoryStorage : IConversationStorage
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
