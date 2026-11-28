# Sufficit AI Harness

A small, trimmable .NET 10 library for running an AI conversation in process.
It has no NuGet dependencies. Applications supply inference and storage, and
can interpret model output before the harness commits a turn.

The harness runs the turn, selects recent history, strips model reasoning
tags, passes cancellation through and uses revision checks to protect writes
from concurrent turns. Genius owns its modules, remote sessions and product
interfaces. Ultima supplies browser inference and IndexedDB storage.

## Use in an application

Download the `Sufficit.AI.Harness` package from the
[releases](https://github.com/sufficit/sufficit-ai-harness/releases) page and
place it in a local NuGet source, or build it from this repository. Reference
the package with the version you downloaded.

```xml
<PackageReference Include="Sufficit.AI.Harness" Version="0.1.1" />
```

```csharp
using Sufficit.AI.Harness;

var runtime = new ConversationRuntime(storage);
var reply = await runtime.SubmitAsync(
    conversationId, instructions, input,
    (request, token) => model.GenerateAsync(request, token),
    cancellationToken: cancellationToken);
```

Implement `IConversationStorage` and have `TrySaveAsync` compare the stored
revision and write atomically. The expected revision is `next.Revision - 1`;
a new conversation starts at revision zero. On a competing write the harness
throws `ConversationChangedException`. Use a stable conversation ID, such as
the owning application's GUID.

The host controls provider selection, authorization and side effects. If it
uses the optional interpreter to propose actions, apply irreversible actions
only after the turn commits and the host authorizes them.

## Contributing

```sh
dotnet test -c Release
dotnet pack src/Sufficit.AI.Harness -c Release -o artifacts
```

Use GitHub issues and pull requests for proposals and changes. Keep
host-specific integrations in their host projects and cover changes to the
turn or storage contract with tests. The project is licensed under [MIT-0](LICENSE).
