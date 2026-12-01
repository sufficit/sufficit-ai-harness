using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Sufficit.AI.Harness;

public sealed partial class ConversationRuntime
{
    private static ConversationTurnResult Replayed(Guid turnId, string reply) =>
        Finish(new(turnId, ConversationTurnStatus.Completed, reply) { WasReplayed = true }, "replayed");

    private string? FindRecordedReply(ConversationSnapshot? snapshot, Guid turnId, string? text)
    {
        if (turnId == Guid.Empty || snapshot is null) return null;
        if (snapshot.Turns.FirstOrDefault(turn => turn.Id == turnId) is { } turn)
        {
            if (text is not null) RequireMatchingInput(string.Equals(turn.User, text, StringComparison.Ordinal));
            return turn.Assistant;
        }

        if (_options.ReplayRetention is not { } retention || snapshot.ReplayEntries is null) return null;
        var entry = ActiveReplayEntries(snapshot.ReplayEntries, retention, _timeProvider.GetUtcNow())
            .LastOrDefault(candidate => candidate.TurnId == turnId);
        if (entry is null) return null;
        if (text is not null)
            RequireMatchingInput(string.Equals(entry.InputFingerprint, Fingerprint(text), StringComparison.Ordinal));
        return entry.Reply;
    }

    private TurnReplayEntry[]? RecordReplayEntry(TurnReplayEntry[]? previous, Guid turnId, string text, string reply)
    {
        if (_options.ReplayRetention is not { } retention) return previous;

        var now = _timeProvider.GetUtcNow();
        var active = ActiveReplayEntries(previous, retention, now);
        if (turnId != Guid.Empty)
            active = active.Append(new(turnId, Fingerprint(text), reply, now)).TakeLast(retention.MaxEntries);

        var entries = active.ToArray();
        return entries.Length == 0 ? null : entries;
    }

    private static IEnumerable<TurnReplayEntry> ActiveReplayEntries(TurnReplayEntry[]? entries,
        TurnReplayRetention retention, DateTimeOffset now) =>
        (entries ?? []).Where(entry => now - entry.CompletedAtUtc < retention.Window).TakeLast(retention.MaxEntries);

    private static void RequireMatchingInput(bool matches)
    {
        if (!matches) throw new ArgumentException("The turn ID already belongs to different input.", "text");
    }

    private static string Fingerprint(string text)
    {
        // Hash UTF-16 code units in little-endian order to preserve ordinal string identity.
        if (BitConverter.IsLittleEndian)
            return Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(text.AsSpan())));

        var bytes = new byte[checked(text.Length * sizeof(char))];
        for (var i = 0; i < text.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i * sizeof(char)), text[i]);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
