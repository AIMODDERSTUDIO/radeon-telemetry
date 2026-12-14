# Change history

[GitHub releases](https://github.com/AIMODDERSTUDIO/radeon-telemetry/releases) · [Source history](https://github.com/AIMODDERSTUDIO/radeon-telemetry/commits/main/)

## Unreleased

- Added overlay and settings examples, a Windows setup guide, hardware reporting templates and a [verification record](docs/VERIFICATION.md).

## 2026-12-12 — Initial public source snapshot

[Source at 82ea945](https://github.com/AIMODDERSTUDIO/radeon-telemetry/tree/82ea9450cec5734e11828fd994b2ee79dd324d89) carries the existing plugin version 1.4.2 and overlay version 1.4.1. These are component versions. This snapshot shipped as source.

- Added the standalone Windows overlay with Radeon hotspot, game, generated and displayed frame counters.
- [Shared preferences](https://github.com/AIMODDERSTUDIO/radeon-telemetry/commit/193d1008cd9648580cbdb4646a5830517b264aac) between standalone and plugin use.
- [Separated extracted helpers by build](https://github.com/AIMODDERSTUDIO/radeon-telemetry/commit/f1a8690260f71ef86bf8a744875bd71569ffb6c0) so rebuilt helpers can coexist with earlier copies.
- [Added regression checks](https://github.com/AIMODDERSTUDIO/radeon-telemetry/commit/ac666504b2ee24da588db0c8debd1597503e8916) for wrong-process readings, stale samples, dropped frames, repeat saves and malformed preferences.
- [Added the standalone build](https://github.com/AIMODDERSTUDIO/radeon-telemetry/commit/82ea9450cec5734e11828fd994b2ee79dd324d89) with PresentMon verification and its license.

The initial snapshot has no published issue fixes to attribute to specific reports. Future entries should link the issue, fix and verification where available.
