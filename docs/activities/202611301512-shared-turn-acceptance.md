# Shared turn acceptance scenarios

The canonical test data lives in
[turn-acceptance.v1.json](../../tests/Sufficit.AI.Harness.Tests/Fixtures/turn-acceptance.v1.json).
Genius and Ultima vendor byte-identical copies so their checkouts and test runs
do not need a network request to load scenarios. Update the canonical fixture
and both copies together when changing the scenarios. The original fixture SHA-256 was
`7d3ef83fdf75a25912a935e5c2b9c272a5d6185f8fbce90affc09940773d06de`.

- Harness simulates a delayed stream, rejects a proposed tool-only reply
  before commit, and replays a persisted reply without inference.
- Genius checks the visible AHP text before cancellation, the correlated
  rejection sent to the fake model, and recovery of an interrupted write.
- Ultima tests rejection and replay against the real isolated world API.
  Chromium uses the normal Guardian confirmation flow and a fake model.
  The browser deliberately loses the successful response. An exact API
  retry returns the original receipt and keeps the lamp at 900 lm, following
  one increase from 850 lm. The Pages workflow runs this browser test before
  publishing.

All 57 Harness Release tests passed. The five focused Genius tests passed.
Ultima's seven server integration scenarios, RulesSmoke, 43 JavaScript
tests, Release WebAssembly publish and isolated Chromium smoke passed.
The fixture exercises visible streaming cancellation in Harness and Genius.
The browser scenario covers tool confirmation, since its local inference
adapter returns a complete response.
