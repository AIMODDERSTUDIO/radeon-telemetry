# What has been verified

## Windows source check · December 14, 2026

The maintainer used Codex to build a clean Git archive of [82ea945](https://github.com/AIMODDERSTUDIO/radeon-telemetry/tree/82ea9450cec5734e11828fd994b2ee79dd324d89) on Windows with the .NET 8 SDK and .NET Framework 4.8 reference assemblies. The SDK and references were supplied with the build script's `-DotNet` and `-FrameworkDir` options.

| Check | Result | Scope |
| --- | --- | --- |
| [Frame tests](../tests/VerifyRates.cs) | Passed | Synthetic 60 game FPS plus 60 generated FPS produced 120 displayed FPS. Separate checks covered dropped frames, stale data, swap chains and wrong process IDs. |
| [Preferences](../tests/VerifyPreferences.cs) | Passed | Repeated saves, restored display position and malformed values. |
| Standalone build | Passed | Compiled the overlay and checked PresentMon 2.6.0 x64 against the pinned digest. |
| Optional plugin build | Passed | Compiled against compatible local Frosty and WebView2 assemblies. The plugin was not installed during this check. |

The [README images](../README.md) use the application's own counter renderer and settings form with sample values. The source check did not run the game or measure frame generation on hardware.

## Hardware and community evidence

On December 14, 2026, the maintainer's [GitHub Traffic dashboard](https://github.com/AIMODDERSTUDIO/radeon-telemetry/graphs/traffic) showed **39 clones from 25 unique cloners** and **22 page views from one unique visitor** for November 30 through December 13. These are repository activity figures. They can include automated tools and maintainer activity. The dashboard requires repository permissions and rolls forward daily.

The maintainer previously tested the packaged plugin on a Radeon RX 7900 XTX. The exact driver and counter comparison for that earlier run are unrecorded. [Contribute a reproducible result](../CONTRIBUTING.md#hardware-checks) for your configuration.

As of December 14, 2026, the [release list](https://github.com/AIMODDERSTUDIO/radeon-telemetry/releases) had no downloadable release assets. There is no verified standalone download or active-user count. Downloads of the separate Frosty installer cannot establish how many people use this optional plugin.

Use [public reports](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues?q=is%3Aissue) to check future hardware results and [release asset data](https://api.github.com/repos/AIMODDERSTUDIO/radeon-telemetry/releases) for future package download counts. A download count measures transfers and can include repeat downloads.
