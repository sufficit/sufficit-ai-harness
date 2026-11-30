namespace Sufficit.AI.Harness;

/// <summary>Optional terminal metadata emitted after the response's text and tool calls.</summary>
public sealed record ModelResponseFinished(ModelResponseFinishReason Reason) : ModelResponseEvent
{
    /// <summary>Whether the provider explicitly reported that output was cut short or filtered.</summary>
    public bool IsIncomplete => Reason is ModelResponseFinishReason.LengthLimit
        or ModelResponseFinishReason.ContentFiltered or ModelResponseFinishReason.Incomplete;
}
