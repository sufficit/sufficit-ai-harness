# Completed turn replay retention

An application can set a time window and a maximum entry count through
`ConversationOptions.ReplayRetention`. The runtime saves an input
fingerprint, reply and completion time in the same revision as the transcript.
The replay lookup extends past transcript eviction and also handles a winner
that has left the transcript before the concurrent loser reloads storage.
The old transcript lookup and default snapshot shape are preserved.

The regression reproduced a model call after the first turn was evicted.
All 70 Release tests passed after the change. The test suite checks a JSON
round trip, input mismatch, exact expiry, count eviction, concurrent replay
and unchanged default behavior.

A local `0.12.0-preview.1` package was tested in isolated consumer worktrees.
Genius passed 140 focused tests on the second batch after a temporary
directory cleanup failure in the first batch. The failing test also passed
alone. Ultima passed Release WebAssembly publishing and the Chromium
Guardian scenario with retention enabled in the test checkout. The package
validation did not change the consumers' production configurations.

Candidate package SHA-256
`3a39b6ae47c4df9e99925474bd3a9c8bb113a18c75f52217fe918f658fe63b7f`.
