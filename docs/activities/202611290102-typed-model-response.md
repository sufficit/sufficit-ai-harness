# Shared model response events

Harness 0.4.0 added provider-neutral events for streamed text, completed
tool calls and reported model errors. Tool arguments remain raw text. The
contract can be consumed independently of the text conversation runtime.
The existing runtime APIs and the package dependency count are unchanged.

The release package SHA-256 is
`dad8241c0657d43186e399e8208c20bbe00264ea083c77e7bd48494163d96e93`.
The release copy and both vendored package copies were compared.
All 21 Harness tests and [release CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46222190824) passed.
[Harness 0.4.0](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.4.0).

- Genius normalizes text and error events and uses the shared completed
  call at dispatch. A mixed response with fragmented arguments passed the
  runtime regression. Local CI passed with 6,160 main tests and five
  environment-dependent skips. Android Release passed.
  [Genius commit](https://github.com/sufficit/sufficit-ai-genius/commit/132cd33954a59bcddaf1ce65e1517115716bfe34).
- Ultima converts the browser model envelope to typed text and tool calls.
  The garden keeps its inspection, validation, regeneration and approval.
  Release publish, RulesSmoke, JavaScript and disposable Chromium tests
  passed. The mixed-response preview passed against the published build.
  [Ultima Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46222502425).
