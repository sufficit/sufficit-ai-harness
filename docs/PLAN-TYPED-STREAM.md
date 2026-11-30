# Typed model streaming

Validate Harness 0.7 telemetry through the Genius production path and add
an optional provider-neutral typed stream for 0.8. Keep storage semantics,
tool execution and host policy boundaries intact.

1. Inspected. Production readback blocked by the live collector allowlist, which only admits the Genius context meter.
2. Completed. Implement typed streaming and validate lifecycle regressions.
3. In progress. Pack, publish and verify the 0.8 release and available consumer checks.

Next action: publish the package and verify exact release assets and consumer compatibility.
