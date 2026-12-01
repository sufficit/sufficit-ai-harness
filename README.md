# Sufficit AI Harness

A small, trimmable .NET 10 library for running an AI conversation in process.
It has no NuGet dependencies. Applications supply inference and storage, and
can interpret model output before the harness commits a turn.

The harness runs the turn, selects recent history, strips model reasoning
tags, passes cancellation through and uses revision checks to protect writes
from concurrent turns.

Applications own inference configuration, retry and context policies, tool
authorization, tool execution and durable effects. Genius integrates the library
on eligible conversation paths and owns its agent sessions and AHP transcript.
Ultima supplies browser inference and IndexedDB storage. Its world API owns
garden writes and receipts. Sufficit AI manages hosted inference and presets.
[Genius architecture](https://github.com/sufficit/sufficit-ai-genius/blob/main/ARCHITECTURE.md)
· [Ultima architecture](https://github.com/sufficit/sufficit-game-ultima/blob/main/ARCHITECTURE.md)

## Use in an application

Download the `Sufficit.AI.Harness` package from the
[releases](https://github.com/sufficit/sufficit-ai-harness/releases) page and
place it in a local NuGet source, or build it from this repository. Reference
the package with the version you downloaded.

```xml
<PackageReference Include="Sufficit.AI.Harness" Version="0.9.0" />
```

```csharp
using Sufficit.AI.Harness;

var runtime = new ConversationRuntime(storage);
var result = await runtime.RunTurnAsync(
    conversationId, turnId, instructions, input,
    (request, token) => model.GenerateAsync(request, token),
    cancellationToken: cancellationToken);
```

Implement `IConversationStorage` and have `TrySaveAsync` compare the stored
revision and write atomically. The expected revision is `next.Revision - 1`;
a new conversation starts at revision zero. Use a stable conversation ID and
generate a turn ID once per submission. The same retained turn ID and input
return the original committed reply without replaying inference. For
`Completed` results, `WasReplayed` distinguishes a recovered reply from a
new commit. It is also true when a concurrent attempt with the same ID
wins the save and this attempt returns the winner's reply. A concurrent
attempt can already have called the model or delivered partial deltas
before it detects the conflict. Applications still deduplicate external
effects with their own operation IDs and receipts.

Set `ConversationOptions.ReplayRetention` to a `TurnReplayRetention` with a
time window and a per-conversation entry limit. It extends replay after a
turn leaves the transcript. A retained transcript turn remains replayable
under the original rules. New completions record the turn ID, a fingerprint
of the input, the reply, and completion time in the same atomic snapshot
write. Replay entries do not enter model context. Once a turn leaves the
transcript and its replay entry expires or is evicted, a new submission with
that ID may run inference again. Expired entries are ignored on read and
pruned on the next successful write with retention enabled.

Existing snapshots can omit `ReplayEntries`. Hosts enabling retention need
to preserve this property when saving snapshots. The feature is disabled
by default. Existing external-operation deduplication remains independent.

Set `ConversationOptions.PreventConcurrentDuplicateTurns` to reject overlapping
submissions for the same conversation and turn ID within one runtime instance.
An identical submission returns `InProgress` with no reply before it reaches
storage, the model, or streaming callbacks. Reusing the active ID with different
input raises `ArgumentException`. When the first submission completes, a later
retry can recover the stored reply with `WasReplayed`. After cancellation or
failure, a retry can acquire the turn again. Other turn IDs and conversations can
run concurrently. The option is disabled by default. Hosts coordinate across
runtime instances and processes when needed.

Use `LookupTurnAsync(conversationId, turnId)` to recover a saved reply without
submitting the turn again. It reads the same transcript and replay retention as
a submission. `Completed` includes the saved reply and takes precedence over
activity observed during the lookup. `InProgress` reflects an execution tracked
by this runtime with `PreventConcurrentDuplicateTurns` enabled. `Unknown` means
the lookup found neither evidence. Another runtime may still be processing the
turn, or its reply may have expired. The lookup never invokes inference or writes
storage. The host authorizes conversation access and decides when to retry.

A storage adapter can throw `ConversationCommitUnconfirmedException` if it
cannot determine whether a write committed. For a turn with an explicit ID,
the runtime returns `CommitUnconfirmed` with that ID and no reply. The host can
call `LookupTurnAsync` to recover the saved reply. An `Unknown` lookup leaves
the commit uncertain. The runtime makes no automatic inference or write retry.
Legacy `SubmitAsync` propagates the storage exception to its caller.

Use `RecordTurnAsync` for scripted or prepared replies and `HistoryAsync` to
read the retained transcript. `RunTurnAsync` reports completion, caller
cancellation, an empty model reply or a revision conflict. Exceptions from
the model, interpreter or storage can still reach the host. `ConversationOptions`
sets the retention and replay limits. Existing callers can keep using
`SubmitAsync` with its exception-based contract.

Use `StreamTurnAsync` when the model can yield text chunks. The callback sees
visible text as it arrives. The completed reply is committed only after the
stream ends, and a replay of a committed turn returns the saved result. Use
the outcome to handle cancellation or a write conflict in the host interface.

Set `ConversationOptions.PrepareHistory` to opt into a host policy that
chooses how many of the oldest replay turns to omit after the replay budget.
`OnHistoryPrepared` synchronously receives the reason and counts for the
request. Each observer can fail independently and inference continues.
Preparation policy failures still reach the caller.
Preparation leaves the stored transcript, instructions, and current input
intact. Hosts with a custom inference loop can call `ContextHistory.Prepare`
with `ContextOverflow` and decide whether to retry.

Provider adapters can share the optional `ModelResponseEvent` contract.
Emit `ModelTextDelta` fragments in order, `ModelToolCall` after collecting
its arguments, and `ModelResponseError` for a provider-reported failure.
Arguments remain raw text for host validation. These types can be used
independently or with `StreamEventsTurnAsync`:

```csharp
var result = await runtime.StreamEventsTurnAsync(
    conversationId, turnId, instructions, input,
    (request, token) => model.StreamAsync(request, token),
    (responseEvent, token) => host.ObserveAsync(responseEvent, token),
    cancellationToken: cancellationToken);
```

The observer receives filtered text and the original tool and error events.
The runtime saves only final assistant text, with the same revision and replay
rules as the text stream. The optional finalizer can supply text for a
tool-only response. Without text the turn remains uncommitted. A provider
error reaches the observer before `ModelResponseException` terminates the
turn and discards incomplete output. Adapters may emit
`ModelResponseFinished` after text and tool events to report the provider's
finish reason. Explicitly incomplete responses (such as a length limit)
return `IncompleteResponse` by default. The observer still receives partial
text and the finish event. The finalizer and save are skipped. Hosts can opt
in with `ConversationOptions.AllowIncompleteModelResponse`. Streams without
a finish event keep the legacy behavior.

Event delivery and finalization happen
before the save, so use them to collect proposals and defer side effects to
the host's post-commit handling.

`ModelToolCall.ReadArguments(out value)` distinguishes a JSON object,
a valid non-object root, and malformed JSON. It preserves the parsed value
for any valid root. The host supplies schema and domain validation.

Use `ModelToolResult` to return host-observed JSON to a provider adapter.
Preserve the original call ID, or assign a stable ID when the provider omits it.
The outcome distinguishes successful, rejected and unconfirmed operations.
The host supplies the payload and decides whether and how to request another
model response. A result is independent of the lifetime of its input JSON.

The host controls provider selection, authorization and side effects. If it
uses the optional interpreter to propose actions, apply irreversible actions
only after the turn commits and the host authorizes them.

## Diagnostics

Subscribe to the `Sufficit.AI.Harness` .NET meter with a local listener or
your application's exporter. Histograms report history preparation time and
retained request turns, inference time, time to first visible text in streaming
turns, and save time. Streaming inference time includes delivery of deltas to
the caller. A turn counter distinguishes committed, replayed, empty, incomplete,
cancelled, conflicting, in-progress, unconfirmed commits and failed turns. Measurements use bounded outcome
tags and contain no prompts, replies, identifiers or tool arguments.

## Contributing

```sh
dotnet test -c Release
dotnet pack src/Sufficit.AI.Harness -c Release -o artifacts
```

Put each C# class in its own file and keep files within 400 lines. Use partial
classes for separate responsibilities.

Use GitHub issues and pull requests for proposals and changes. Keep
host-specific integrations in their host projects and cover changes to the
turn or storage contract with tests. The project is licensed under [MIT-0](LICENSE).
