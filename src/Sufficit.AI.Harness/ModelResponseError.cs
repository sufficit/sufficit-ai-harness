namespace Sufficit.AI.Harness;

/// <summary>A provider-reported error. The host decides whether it can retry.</summary>
public sealed record ModelResponseError(string Message) : ModelResponseEvent;
