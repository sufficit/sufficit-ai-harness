# Report unconfirmed conversation commits

1. Complete — add an explicit storage signal and typed turn outcome.
   Prove that lookup can recover a committed reply or report unknown, with
   no additional inference or write. Preserve the legacy exception contract.
2. Complete — validate Release tests, packages, and consumers. Exercise the
   real Ultima IndexedDB adapter with an injected lost acknowledgment.

The explicit storage signal is `ConversationCommitUnconfirmedException`.
Only the save phase maps this exception to `CommitUnconfirmed` for a turn
with an explicit ID. The result contains the ID and no reply. The runtime
releases local tracking and leaves reconciliation to the host through
`LookupTurnAsync`. Legacy submission propagates the original exception.
The save timer and typed turn counter record `commit_unconfirmed`.

Three regression cases propagated the storage signal before the runtime
mapping was added. All 81 Release tests then passed. Coverage includes a
committed answer, a missing record and cancellation during the save report.
The lookup does not make a second inference or write. Both packages built.

The local `0.12.0-preview.4` package passed 27 Genius tests at `b02466fa`.
Ultima at `7ab81cf` published its Release WebAssembly build and passed the
Chromium Guardian scenario in an isolated checkout. The fault injection
waited for the real IndexedDB transaction to commit, then failed the
JavaScript acknowledgment. The browser adapter signaled the Harness
exception under that fault, and the host probe recovered the saved turn
with one inference and one write. The consumer changes were validation
fixtures. The production adapter and application policies are unchanged.

Candidate package SHA-256
`024b749cb12b818ef0a35a053a69d36e0338b4710c819907548eec16b88ceeb0`.
