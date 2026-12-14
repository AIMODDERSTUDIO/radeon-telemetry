# Radeon Telemetry roadmap

These are proposed maintenance priorities. Each item includes a way to check the result. [Current evidence](docs/VERIFICATION.md) · [Open issues](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues)

## Next checks

- **Missing frame type information.** Add synthetic samples with missing frame tags and repeated frames. Verify that unavailable readings stay distinct from zero and that repeated frames do not inflate Game FPS.
- **Moving between monitors.** Test saved positions when a monitor is disconnected or Windows scaling changes. Check that the overlay stays reachable after restart.
- **Driver coverage.** Collect [hardware reports](CONTRIBUTING.md#hardware-checks) from additional Radeon models. Record the driver, display mode and comparison method for each published result.

## Before a packaged release

- Build from a clean checkout, run both test programs and verify the pinned PresentMon download.
- Check manual startup, plugin startup and exit on Windows. Confirm that closing the overlay ends its capture session.
- Record the tested commit, component versions, known limitations and checksums for any distributed binaries in the [change history](CHANGELOG.md).

If you can reproduce a problem, [open an issue](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues/new?template=bug_report.md) with a small example. Link the fix and regression test when the issue is resolved.
