# Contributing to Radeon Telemetry

A useful first contribution is a [hardware result](#hardware-checks) or a small test for one counter. Check [open issues](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues) and the [roadmap](ROADMAP.md) before starting a larger change. For sensitive findings, use [the security policy](SECURITY.md).

## Code changes

1. Fork the repository and create a branch for one change. Follow the [Windows setup](README.md#build-for-windows).
2. Run `.\build.ps1 -TestOnly` before and after your change. The command needs the SDK and reference assemblies, but no running game, GPU or network download.
3. For counter changes, add synthetic rows to [VerifyRates.cs](tests/VerifyRates.cs). For preference changes, use a temporary settings path as in [VerifyPreferences.cs](tests/VerifyPreferences.cs). Show the failing case and expected result.
4. Run `.\build.ps1` to check standalone compilation. For plugin changes, also [build the adapter](README.md#optional-frosty-plugin) against a separate compatible install.
5. Open a pull request with the behavior before and after, test results, and hardware checks you could not run. Include a cropped screenshot for visible changes.

Keep the standalone build independent of Frosty. Contribute only material you can share under GPL-3.0-only. Keep binaries, game assets, private host code and raw trace files out of the repository.

## Hardware checks

Record Windows version, GPU, driver, display mode, frame generation setting and whether you used the standalone overlay or plugin. If you only have time for one check, report that one.

1. Enable **Show on desktop**, move the overlay with **Alt+T**, then restart. Check position and selected counters.
2. In Battlefront II, compare the counters with a reference tool. Name the tool and the metric you compared. If supported, repeat with frame generation enabled. Distinguish a dash from a measured zero.
3. Close the game and check for stale readings. Exit the overlay and check that its PresentMon session stops.
4. For plugin changes, try manual and automatic startup in an isolated Frosty installation. Check light and dark settings dialogs.

[Share a hardware result](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues/new?template=hardware_result.md) or [report a bug](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues/new?template=bug_report.md). Remove private paths, account names, player identifiers and unrelated windows from any evidence.

## How Codex helps with maintenance

The maintainer used Codex to check a clean source build, run both test programs and capture the interface examples in the README. For future fixes, a useful task is to turn a redacted report into a small synthetic test, then compare the results before and after the patch. Review generated changes and rerun the tests before relying on them. Live driver behavior still requires a hardware check.
