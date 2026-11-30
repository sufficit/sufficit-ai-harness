# Typed model streaming

Validate Harness 0.7 telemetry through the Genius production path and add
an optional provider-neutral typed stream for 0.8. Keep storage semantics,
tool execution and host policy boundaries intact.

1. Inspected. Production readback blocked by the live collector allowlist, which only admits the Genius context meter.
2. Completed. Implement typed streaming and validate lifecycle regressions.
3. Completed. Pack, publish and verify the 0.8 release and available consumer checks.

Blocked next checkpoint: validate the three live scenarios after the receiver admits the bounded Harness meter. The current collector discards the meter at both scope and metric-name filters. The buffered Genius provider path does not emit the Harness first-visible-text histogram.

[Verified 0.8 release and consumer checks](activities/202611301043-typed-stream-release.md)
