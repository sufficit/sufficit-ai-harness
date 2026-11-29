# Turn telemetry

The Harness emits opt-in .NET meter measurements for history preparation,
inference, first visible streaming text, save time and turn outcomes.
No conversation data is attached. The application chooses listeners and
exporters. A measurement callback failure does not abort the turn.

The package moves to 0.7.0 and includes the history observer isolation fix.
Release tests passed (46), including measurement ordering, replay and a
throwing listener. Release packaging passed.
