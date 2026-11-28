# Standalone Sufficit AI Harness

## Investigation

Ultima consumed the Genius Embedded preview for local conversations. Genius
also used its replay budget and streaming reasoning filter. The pilot had no
runtime package dependencies and could move to a public repository.

## Changes

- Published the .NET 10 harness under the `Sufficit.AI.Harness` namespace
  and MIT license with tests and GitHub-hosted CI.
- Preserved the host-provided inference and storage contracts, cancellation,
  revision checks, bounded replay and reasoning-tag filtering.
- Genius consumes the harness for replay and filtering. Its modules, remote
  sessions, recovery tools and frontend remain part of Genius.
- Ultima consumes the same package and owns its browser inference adapters
  and IndexedDB storage. Both projects pin the identical release artifact.

## Validation and delivery

- The [harness CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46090955617)
  passed. The [v0.1.0 release](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.1.0)
  contains a single .NET assembly and no NuGet dependencies. The published
  package matches both vendor copies and has SHA-256
  `15c3e2bde4c26bcc66aa4f4072d45c1482fb57929fac2a506124644a623595e9`.
- Genius commit `d2bb95437e1adf3132d91df707754067d509babb` passed local CI,
  including 6,125 main-suite tests and signed recovery-plugin compatibility.
  The Android Release build passed.
- Ultima commit `674173f0e80e1fa2ec18f5f2122e7baac86ae3e0` passed its C# and
  JavaScript checks and Release publish. The harness was 5,891 bytes in the
  Brotli-compressed WebAssembly module. The Chromium dialogue regression
  passed with simulated inference in worker and main-thread modes. The
  published game reported the expected build and passed the worker regression.
  [GitHub Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46091069652)
- The [Genius remote CI](https://github.com/sufficit/sufficit-ai-genius/actions/runs/46091601257)
  passed, including the packaged CLI runtime verification.
