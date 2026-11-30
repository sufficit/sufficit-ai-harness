# Model response finish

Share an optional provider-neutral response finish event. Preserve existing
adapters and let hosts decide whether incomplete output can be used.

1. Completed. Add the Harness contract and tests for a truncated response,
   a host override, and a legacy stream. Run Release tests and pack.
2. In progress. Adopt the package in Genius and Ultima where provider metadata is
   available. Test a partial reply terminated by a generation limit in both.
3. Pending. Verify repository gates and record delivery. Verify package
   availability separately before committing package references.

Harness validation passed locally with 64 Release tests and a Release package.
