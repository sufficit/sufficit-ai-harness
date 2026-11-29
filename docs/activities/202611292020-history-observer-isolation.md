# History observer isolation

`ContextHistory.Prepare` invokes history observers synchronously and
isolates each observer's exceptions. The prepared replay reaches the model,
and observers later in the delegate still receive the same notification.
An exception or invalid selection from the host's preparation policy
still reaches the caller before any observer runs.

Three regression cases failed before the fix. They passed after the fix
and verified that buffered and streaming turns both reach inference and
store the reply, and that a later observer receives the event. All 44
Release tests passed, including the C# file layout checks. A local
package was produced successfully. Genius uses the existing preparation
API without an observer, and Ultima has no usage of the observer hook.
