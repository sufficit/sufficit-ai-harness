# Hosted turn telemetry with Genius

Verified the Harness telemetry on an isolated executor in production Run.

1. Completed. Publish the optional typed stream in Harness 0.8.
2. Completed. Extend the scoped Run collector and verify the live write path.
3. Delivered to main. Genius uses Harness 0.8 on its existing eligible
   conversation path and measures the first visible text. The 199 focused
   tests and the full 6,193-test Release project passed. The Linux CI and
   image publication are tracked below.
4. Completed for isolated probes through the production collector. The
   central store returned committed, cancelled and replayed outcomes from
   the Harness and first text, successful completion and cancellation from
   the updated Genius path. Genius deduplicated a re-submission upstream
   without another provider call.
5. Completed. Hosted-turn metrics and fixture retirement were verified in production Run.

[Verified 0.8 release and consumer checks](202611301043-typed-stream-release.md)

[Run collector rollout and production metrics](https://github.com/sufficit/sufficit-services-run/blob/6accc03/docs/activities/202611301054-harness-metrics-collector.md)

[Genius stream and collector evidence](https://github.com/sufficit/sufficit-ai-genius/blob/d6c3a52c/docs/activities/202611301057-harness-live-metrics.md)

[Genius Linux CI and immutable image](https://github.com/sufficit/sufficit-ai-genius/actions/runs/46437550407)

## Hosted image verification

1. Completed. Verify the immutable image and find the supported owner-authenticated Run path.
2. Completed. Provision an isolated executor through the normal cloud-session
   flow. Workspace `f1e93f7f-c833-4367-88f1-36113d50c54d` ran Genius
   `0.188.0-dev.13`, OCI revision `52c761f786e4d9744f4fdd7db970b404a09d37b7`
   and image digest
   `sha256:9312fe336366c3fba84ba5e5e44f78578e08e9acc361f92f5c43e432cca34871`.
   The running digest matched the deployment, and the OCI revision includes
   `81b84a5e03dfc49af80df533c76ba716a8bed334`.
3. Completed. The owner authorized the isolated workspace through the
   Genius device flow. The resumed executor ran Genius `0.188.0-dev.17`,
   OCI revision `3f369bd9416b5ab7e9b134b9e6ca38644bdfe032`, and image digest
   `sha256:34d74ad7ab42199ce90447744282accd060f76af941298186890a2a7b637b8f2`.
   That revision includes the instrumentation commit. The executor confirmed
   the workspace binding for session `026b7e5e-4660-4370-a56c-ee61f2e09fc7`.
   The first turn streamed and completed. Resending its client message ID and
   payload to the executor returned HTTP 202 without a new turn. A second
   turn streamed, then the stop request returned HTTP 204 and the event
   stream recorded `chat/stopped-turn-note`.

   On 2026-11-30 central VictoriaMetrics returned the following cumulative
   values for the new service instance `928f7c13-e020-402a-bd83-a1d0f029bab0`:

   | Metric | Outcome | Value |
   | --- | --- | ---: |
   | `genius.hosted.turn.first_visible_text_count` | | 2 |
   | `genius.hosted.turn.outcomes` | `completed` | 1 |
   | `genius.hosted.turn.outcomes` | `cancelled` | 1 |
   | `genius.hosted.turn.outcomes` | `replayed` | 1 |

   Both real turns had visible text. The replay check used the executor API
   to reach runtime deduplication after the ordinary cloud-session send.
4. Completed. The reviewed workspace discard returned successfully. The workspace
   and executor lookups returned HTTP 404 and the executor namespace was removed.
   The local `/cloud-sessions` provisioning journal still enumerated the old
   record after removal. The executor, workload and persistent volume claims
   were gone.
