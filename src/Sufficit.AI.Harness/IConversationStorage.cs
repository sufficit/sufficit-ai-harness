namespace Sufficit.AI.Harness;

public interface IConversationStorage
{
    ValueTask<ConversationSnapshot?> LoadAsync(string id, CancellationToken cancellationToken);

    /// <summary>Write only if the current revision equals next.Revision minus one. A missing conversation has revision zero.</summary>
    /// <returns>True for a confirmed write or false for a rejected revision.</returns>
    /// <exception cref="ConversationCommitUnconfirmedException">The adapter cannot tell whether the write committed.</exception>
    ValueTask<bool> TrySaveAsync(string id, ConversationSnapshot next, CancellationToken cancellationToken);
}
