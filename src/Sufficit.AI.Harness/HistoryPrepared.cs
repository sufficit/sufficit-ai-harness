namespace Sufficit.AI.Harness;

/// <summary>Describes a successful request history preparation, including when no items were omitted.</summary>
public readonly record struct HistoryPrepared(ContextPreparationReason Reason, int OriginalCount, int RetainedCount)
{
    public int RemovedItems => OriginalCount - RetainedCount;
}
