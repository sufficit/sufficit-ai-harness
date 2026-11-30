# Typed model streaming

Finish production verification of the Harness telemetry with Genius.
Keep the Genius provider, retry, tool and storage behavior intact.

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
5. Blocked on owner authorization. The isolated Run executor is running an
   image that includes the change. Hosted-turn metrics still need verification.

[Verified 0.8 release and consumer checks](activities/202611301043-typed-stream-release.md)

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
3. Blocked. Delegation returned `delegation_requires_recent_login`. The
   official device flow is awaiting owner authorization. After authorization,
   advance the cloud-session flow, exercise completion, cancellation and replay,
   and read the corresponding metrics in central VictoriaMetrics.
4. Pending. Retire the fixture and record the evidence.
