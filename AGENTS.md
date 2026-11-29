# Sufficit AI Harness

The Harness is an embeddable, trimmable .NET 10 library under MIT-0. Keep its
runtime free of NuGet dependencies and usable in-process in Genius and in
the Ultima browser build.

- Keep the public API provider-neutral. The Harness owns reusable conversation
  mechanics, response contracts and optional structural helpers. Applications
  choose providers and storage, supply instructions and schemas, and control
  validation policies, retries, permissions and tool execution. Genius owns
  plugins, remote sessions and product interfaces. Keep domain instructions
  in host-owned data rather than adding phrase or game rules to the library.
- Preserve compatibility with existing consumers and stored conversations.
  Add optional APIs when possible. Keep parsing and validation separate from
  application-specific meaning or authorization. Preserve raw provider output
  when callers need it for diagnosis or correction.
- Use one C# class or record class per file and at most 400 physical lines
  per file. Split responsibilities with partial classes. Keep layout checks
  in the unit suite and run them in CI.
- Write documentation and comments in English. Put active plans in
  `docs/PLAN-*.md`, update checkpoints as they change, and convert completed
  plans to `docs/activities/YYYYMMDDHHmm-<slug>.md` in America/Sao_Paulo time.
  Preserve validation results and update references when moving a plan.
- Run `dotnet test -c Release` and
  `dotnet pack src/Sufficit.AI.Harness -c Release --no-restore -o artifacts`.
  Validate affected consumers and the Git diff. Keep public CI on GitHub-hosted
  runners. Commit and push authorized changes to main after validation,
  preserving other work. Verify release assets and deployments separately.
