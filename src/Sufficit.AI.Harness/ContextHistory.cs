namespace Sufficit.AI.Harness;

/// <summary>Prepares a view of history for inference using an optional host policy.</summary>
public static class ContextHistory
{
    /// <summary>Projects the chronological suffix selected by the policy and reports the resulting counts.</summary>
    /// <remarks>The source collection is left intact. A policy receives a shallow read-only snapshot.</remarks>
    /// <exception cref="InvalidOperationException">The policy returned a count outside the history bounds.</exception>
    public static IReadOnlyList<T> Prepare<T>(
        IReadOnlyList<T> history,
        ContextPreparationReason reason,
        HistoryPreparationHook<T>? prepare = null,
        Action<HistoryPrepared>? onPrepared = null)
    {
        ArgumentNullException.ThrowIfNull(history);
        var originalCount = history.Count;
        var retained = history;

        if (prepare is not null)
        {
            var snapshot = history.ToArray();
            var readOnly = Array.AsReadOnly(snapshot);
            var removed = prepare(readOnly, reason);
            if (removed < 0 || removed > snapshot.Length)
                throw new InvalidOperationException("The history hook returned a count outside the history bounds.");

            retained = removed == 0 ? readOnly : Array.AsReadOnly(snapshot[removed..]);
        }

        onPrepared?.Invoke(new(reason, originalCount, retained.Count));
        return retained;
    }
}
