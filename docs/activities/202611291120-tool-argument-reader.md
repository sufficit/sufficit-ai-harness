# Optional tool argument reader

## Changes

Added [AGENTS.md](../../AGENTS.md) with the provider-neutral scope, dependency
and compatibility rules, file layout, validation and delivery conventions.
Harness 0.5.0 adds an optional reader on ModelToolCall. It distinguishes a
JSON object, a valid non-object root, and malformed JSON. Valid roots remain
readable after the method returns. Hosts continue to own schema, recovery,
approval and tool execution.

## Validation and delivery

- The Harness passed 32 tests and [public CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46271233538).
  The [0.5.0 asset](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.5.0)
  matched the vendored packages. SHA-256
  `e0cdf6727ffebfc0496b51fa9ac1f82abb8e171aa7086bd79aa293bf5602de7c`.
- Genius preserves valid roots for its dispatcher and translates malformed
  input through the existing failure path. Local CI passed with 6,162 tests
  in the main suite and five environmental skips. Android Release passed.
  The final base added an independent frame-read test adjustment. Release,
  84 focused .NET tests, 67 browser JavaScript tests and the live extension
  lifecycle passed on that base. The earlier iframe timeout reproduced once
  during comparison, followed by passes on both revisions. Its cause was
  not established.
  [Genius commit](https://github.com/sufficit/sufficit-ai-genius/commit/d6fd77ebd75fc82fadf26d63f20ba3522a216fd4).
- Ultima requires object arguments before game validation. Chromium confirmed
  that malformed JSON and an array each received a single regeneration
  without a write, and that a valid preview could then be confirmed. The
  regression passed locally and against the published build. Release,
  RulesSmoke and JavaScript checks passed.
  [Ultima Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46271470959).
