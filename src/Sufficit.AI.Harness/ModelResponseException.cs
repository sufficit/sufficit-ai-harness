namespace Sufficit.AI.Harness;

/// <summary>Signals that a provider reported a terminal error during streaming.</summary>
public sealed class ModelResponseException : Exception
{
    public ModelResponseException(ModelResponseError error) : base("The model provider reported a streaming error.")
    {
        Error = error ?? throw new ArgumentNullException(nameof(error));
    }

    /// <summary>The original error reported by the provider.</summary>
    public ModelResponseError Error { get; }
}
