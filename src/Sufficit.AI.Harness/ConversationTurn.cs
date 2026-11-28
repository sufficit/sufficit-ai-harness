namespace Sufficit.AI.Harness;

public sealed record ConversationTurn(string User, string Assistant)
{
    /// <summary>Older snapshots and turns from SubmitAsync may omit the ID.</summary>
    public Guid? Id { get; init; }
}
