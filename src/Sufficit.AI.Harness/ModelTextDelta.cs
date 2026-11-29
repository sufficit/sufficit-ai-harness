namespace Sufficit.AI.Harness;

/// <summary>A fragment of assistant text, in arrival order.</summary>
public sealed record ModelTextDelta(string Text) : ModelResponseEvent;
