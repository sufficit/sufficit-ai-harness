# Pluggable context preparation

The Harness exposes an optional history preparation hook and a typed event
with the reason and counts. The host chooses how many of the oldest items
to omit, and the Harness projects a suffix for inference. The conversation
runtime calls the hook after applying the replay budget in both buffered and
streaming inference. Stored history, instructions, and the current user
message stay intact. Custom inference loops can use the same contract when
handling a provider rejection.

Genius uses the hook with its built-in overflow policy. It bounds older tool
outputs first. If none can shrink, it omits the older half of replayed
provider items and adds a notice. The session limits recovery to two
attempts and retries when the request shrinks. Two or three replay items
previously changed despite zero net reduction. The regression reproduced
on the original Genius revision and passes with the new policy.

- The Harness passed 40 tests locally and in
  [public CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46293120409).
  The [0.6.0 release asset](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.6.0)
  matches the Genius vendored package. SHA-256
  `582179458f0172724492020d14d051244700380a48c7020229ae0af97e4164ff`.
- Genius passed all 13 focused recovery tests, the local CI including
  6,166 main tests and five environment-dependent skips, and the Android
  Release build.
  [Genius integration](https://github.com/sufficit/sufficit-ai-genius/commit/52586c6de45f228a46c834c9030f9da5d2288274).
