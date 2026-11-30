# Typed streaming in Harness 0.8.0

## Changes

`StreamEventsTurnAsync` delivers filtered text, raw tool calls and provider
errors to the host. Text streaming uses the existing revision and replay
checks. The observer can gather tool proposals and an optional finalizer can
supply text for tool-only responses. A provider error reaches the observer
before the stream fails and partial text is discarded. The event contract
does not require a provider SDK or change the stored conversation schema.

## Validation and delivery

- All 51 Harness tests passed locally and in [CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46431036545).
- The [public release](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.8.0)
  contains the exact artifact built by CI at `effb0e3`. The downloaded
  package matched byte for byte. Its SHA-256 is `8a3480e77a094b58a35b08a72ba3b9a0a4838700996cd57ff835178480ed8bce`.
- In isolated worktrees using the release artifact, the Genius filtered
  suite passed 187 tests and Ultima published its Release WebAssembly build
  locally. Consumer source and deployed packages were outside this release.
- Five Genius exporter tests passed with 0.7.0 on a local collector.
  The [hosted executor validation](202611301428-hosted-turn-telemetry.md)
  later confirmed first text and all three outcomes in central VictoriaMetrics.
