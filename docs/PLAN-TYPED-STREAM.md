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
5. Pending. Verify adoption on a hosted image after Linux CI and image
   publication. The isolated probes did not switch any production executor.

[Verified 0.8 release and consumer checks](activities/202611301043-typed-stream-release.md)

[Run collector rollout and production metrics](https://github.com/sufficit/sufficit-services-run/blob/6accc03/docs/activities/202611301054-harness-metrics-collector.md)

[Genius stream and collector evidence](https://github.com/sufficit/sufficit-ai-genius/blob/d6c3a52c/docs/activities/202611301057-harness-live-metrics.md)

[Genius CI and immutable image](https://github.com/sufficit/sufficit-ai-genius/actions/runs/46433576013)
