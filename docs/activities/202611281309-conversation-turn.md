# Reusable conversation turn lifecycle

## Changes

Added stable IDs and structured outcomes for generated turns, direct
recording of prepared replies, transcript reads and configurable replay and
retention. Existing SubmitAsync calls and snapshots without IDs remain
supported. The same retained ID and input return the committed result after
reload or a concurrent write.

## Validation and delivery

- Eight Release tests and [Harness CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46163085215)
  passed. The MIT-0 package has zero NuGet dependencies. Its release asset
  matched the validated artifact. [Release 0.2.0](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.2.0)
- Ultima uses the lifecycle for the Guardiã and the prepared-reply path for the
  Andarilho. Chromium passed the Guardiã conversation on the published build
  with simulated inference and confirmed that legacy turns remain readable
  and new replies carry IDs without duplicate records.
  [Ultima deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46163270445)
