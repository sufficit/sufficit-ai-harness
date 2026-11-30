# Correlated tool results

Provide a dependency-free, provider-neutral tool result and pilot it in Ultima.
Host policy and execution remain in the application.

1. Completed. Implement the optional result contract and test correlation,
   outcome and payload lifetime. Pack and validate the Harness release.
2. In progress. Integrate the result into the Guardiã's inspection and confirmed
   edit flow. Test confirmed, rejected and replayed edits against host state.
3. Pending. Verify both repositories, record delivery and close the plans.

Validation uses Harness Release tests and packaging, Ultima RulesSmoke and
Release WebAssembly publishing, and the game CI deployment.
