namespace Sufficit.AI.Harness;

/// <summary>Budget for a contiguous tail of conversation history, selected newest first.</summary>
public struct ReplayBudget(int items, long characters, long attachmentBytes = 0)
{
    private int _items = items;
    private long _characters = characters;
    public long AttachmentBytesRemaining { get; private set; } = attachmentBytes;
    public bool HasCapacity => _items > 0;

    public bool TryInclude(int characters, long attachmentBytes = 0)
    {
        if (!HasCapacity || characters > _characters || attachmentBytes > AttachmentBytesRemaining)
            return false;
        _items--;
        _characters -= characters;
        AttachmentBytesRemaining -= attachmentBytes;
        return true;
    }
}
