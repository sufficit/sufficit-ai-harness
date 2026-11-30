# Model response finish

Share an optional provider-neutral response finish event. Preserve existing
adapters and let hosts decide whether incomplete output can be used.

1. Completed. Add and publish the Harness contract. Verify Release tests
   and the package from CI.
2. Completed. Integrate the published package and validate the consumers.
3. In progress. Verify that an Ultima Pages build containing the change
   reaches production. The active build is on a descendant of the
   implementation commit.

## Verified

- Harness passed 64 Release tests locally and on GitHub-hosted
  [CI run 46532194463](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46532194463).
  The [0.10.0 release](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.10.0)
  asset matched the original CI artifact and both vendored copies.
  SHA-256 is
  `8a37afba01dc49628e5d44738fa21df33ebbf422739378da97c49e882104dd90`.
- Genius commit [5cbe9f2e](https://github.com/sufficit/sufficit-ai-genius/commit/5cbe9f2e)
  built the Release solution and passed 6,370 tests in the main suite,
  plus the four plugin suites and local CI gates. The regression covers
  streamed text, explicit incomplete metadata, usage and pending tools
  in both local and hosted sessions.
- Ultima commit [30229d0](https://github.com/sufficit/sufficit-game-ultima/commit/30229d0)
  passed Release WebAssembly publishing, RulesSmoke, 44 JavaScript checks,
  garden and Guardian telemetry server integration, and Chromium acceptance.
  A truncated response left the world and history unchanged and produced
  no confirmation. The same browser test covered rejection and receipt replay.
- The shared acceptance fixture is byte-identical in all three repositories.
  SHA-256 is `a8fd7e3d9ee0c1a95f3b17cba06d7ff9d3309b25ffa396800e25724d284a6b04`.

## Production verification

The Pages concurrency policy superseded runs 46532511544 and 46533249136
when newer commits landed. The Guardian changes are present and identical
at descendant `741b5ed`, tracked by
[Pages run 46533972398](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46533972398).
The public build endpoint still returned `3135fcee` at the last check.
Verify the public build SHA and confirm it contains 30229d0 before closing.
