namespace Sufficit.AI.Harness;

/// <summary>The provider's reason for ending a single model response.</summary>
public enum ModelResponseFinishReason
{
    Unknown,
    Stop,
    LengthLimit,
    ToolCalls,
    ContentFiltered,
    Incomplete,
}
