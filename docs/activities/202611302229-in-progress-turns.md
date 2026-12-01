# Prevent overlapping duplicate turns

- [x] Add the opt-in contract and regression tests, then reserve active turns before storage or inference.
- [x] Validate the Harness, package, and affected consumers. Document the scope.

`ConversationOptions.PreventConcurrentDuplicateTurns` defaults to false.
When enabled, a runtime reserves an explicit turn ID within its conversation
until the turn exits. An identical overlapping submission returns
`InProgress` before touching storage or the model. A different input for an
active ID raises the existing input-mismatch exception. Completion keeps the
existing replay contract, and cancellation or failure releases the ID.
The turn counter records the `in_progress` outcome.

The regression first failed because a duplicate reached the streaming
provider. All 73 Release tests passed after implementation. The tests cover
the storage bypass, model and streaming callbacks, independent conversations,
a single saved revision, replay, input mismatch, cancellation, and failure.

Both the standard package and local candidate built successfully. The
`0.12.0-preview.2` candidate was tested in isolated consumer checkouts.
Genius at `a55fbaa5` passed 140 focused tests with 61 compiler warnings.
Ultima at `c8acaea` passed Release WebAssembly publishing and the Chromium
Guardian scenario with the option enabled. The consumer production
configurations were outside the validation scope.

Candidate package SHA-256
`0d62de72bae40e4a76d8735f10b7524b63aebd63394d1bc1f0980f4fedb5701b`.
