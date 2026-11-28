# C# file layout and streamed conversation turns

## Changes

Split the conversation contracts into one class or record class per file.
The test suite verifies that layout, checks 400 physical lines, and accepts
partial files for nested types. Both checks use the .NET SDK parser.

Added the optional StreamTurnAsync API. It reports visible text through a
host callback and commits the completed answer once. Cancellation leaves
streamed fragments outside persisted history.

## Validation and delivery

- Twenty Harness tests and the [release CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46164194116) passed.
- The [MIT-0 package 0.3.0](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.3.0)
  has no NuGet dependencies. Ultima pins the byte-identical release.
- Game browser validation exercised the existing buffered inference adapters.
  Streaming was tested at the Harness API with simulated deltas.
- The [Ultima Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46164551064)
  passed, and Chromium verified the Guardiã conversation on its published build.
