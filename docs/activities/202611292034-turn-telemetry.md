# Turn telemetry

The Harness emits opt-in .NET meter measurements for history preparation,
inference, first visible streaming text, save time and turn outcomes.
No conversation data is attached. The application chooses listeners and
exporters. A measurement callback failure does not abort the turn.

The package moves to 0.7.0 and includes the history observer isolation fix.
Release tests passed (46), including measurement ordering, replay and a
throwing listener. Release packaging passed.

## Release and downstream validation

The v0.7.0 release points to `cbfb1d0`. Both consumers vendor the same
artifact verified by SHA-256
`8d2374296cfed5dbfbbd44262e475d0cacce5047209a50fbb05c999ae214dc3b`.
[Release](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.7.0) ·
[Harness CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46324069842)

Genius main adopted the package and extended its opt-in OTLP exporter.
Its main Release suite passed 6,183 tests. The updated focused suite
passed 24 tests including loopback export from a real turn. This work
verified source and local export. The Genius deployment was outside the
package release scope.
[Genius integration](https://github.com/sufficit/sufficit-ai-genius/commit/853e7e35) ·
[Genius CI](https://github.com/sufficit/sufficit-ai-genius/actions/runs/46324855832)

Ultima main adopted the same package. Release publish, RulesSmoke, Node
tests and seven server integration scenarios passed. A Chromium smoke
test passed against live Pages revision `465ba24`.
[Ultima integration](https://github.com/sufficit/sufficit-game-ultima/commit/3cf97de) ·
[Pages verification](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46324598884)

The browser qualification verified that LFM2.5-350M proposed light green
and changed both lanterns only after approval. A follow-up requesting
blue returned text and no tool call. Two external profile experiments
also returned text on that follow-up. The map stayed green, and the
unqualified profiles were kept out of the release. The reproducible
scenario is opt-in in the browser qualification fixture.
[Guardian evaluation](https://github.com/sufficit/sufficit-game-ultima/blob/bec64a8/docs/activities/202611292051-harness-guardian-qualification.md)
