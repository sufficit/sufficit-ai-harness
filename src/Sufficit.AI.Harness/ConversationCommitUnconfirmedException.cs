namespace Sufficit.AI.Harness;

/// <summary>The storage adapter could not determine whether a requested conversation write committed.</summary>
public sealed class ConversationCommitUnconfirmedException : Exception
{
    public ConversationCommitUnconfirmedException(Exception? innerException = null)
        : base("The conversation commit could not be confirmed.", innerException) { }
}
