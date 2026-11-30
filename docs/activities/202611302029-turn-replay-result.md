# Turn replay result

`ConversationTurnResult.WasReplayed` marks a completed turn whose reply
was loaded from storage. Both an early replay and a concurrent save won
by the same turn ID set the property. New commits and conflicts with
another turn ID leave it false. The existing constructor, deconstruction,
status and stored conversation shape are preserved.

The regression failed before the replay path populated the property.
All 64 Release tests passed locally and on
[GitHub Actions](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46536903481).
The tests covered prepared replies, plain and typed streams, concurrent
writes, and consistency with the existing replay metric. A separate .NET
consumer installed the CI package and verified a new commit, a replay,
the existing three-value deconstruction, and a single storage write.

[Harness 0.11.0](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.11.0)
was published from commit `688874d`. The downloaded release asset matched
the CI artifact with SHA-256
`9277bdf803991cde1c1180d9f5cd95dce7d3008defd978b31d150ca403633ae7`.
