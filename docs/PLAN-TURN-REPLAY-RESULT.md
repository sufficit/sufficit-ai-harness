# Turn replay result

Expose whether a completed turn reused its stored reply. Keep the existing
constructor, status, storage shape, and behavior of the conversation runtime.

1. Completed. Add the result property and verify new writes, cached replies,
   concurrent attempts, and streaming.
2. In progress. Run Release tests, pack and publish the verified CI artifact.
3. Pending. Check the published package and record delivery.

The regression failed before the replay path set the property. All 64 Release
tests passed after the change, and the Release package built locally.
