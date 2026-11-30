# Correlated tool results

The optional ModelToolResult contract preserves a tool call identifier, the
host-observed outcome and a cloned JSON payload. A host may assign the identifier
when a model adapter omits it. Provider mapping, tool execution, retries and
authorization remain host responsibilities. The core adds no dependencies.

All 55 tests passed locally and on GitHub-hosted CI. The package was released
from the verified CI artifact. The downloaded asset matched the original bytes
with SHA-256 e4ab344db2d98dd642bdbb8ce20c54695cfb7e2ea46cf52325561b47830b44f8.

Ultima consumes that exact package in commit c3bc658d047585e25e699a93579f60c8f8ee34f9.
The hosted game build and receipt capability were verified. The integration
suite used authoritative state to verify a confirmed lamp change, rejection,
replay without another mutation, and a confirmed action batch.

- [Harness CI](https://github.com/sufficit/sufficit-ai-harness/actions/runs/46475112461)
- [Harness 0.9.0](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.9.0)
- [Ultima Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46475738681)
