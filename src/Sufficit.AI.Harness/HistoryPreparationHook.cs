namespace Sufficit.AI.Harness;

/// <summary>Selects how many of the oldest items to omit from the request history.</summary>
/// <remarks>History is in chronological order. The return value must be between zero and its count.</remarks>
public delegate int HistoryPreparationHook<T>(IReadOnlyList<T> history, ContextPreparationReason reason);
