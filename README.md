# Radeon Telemetry

A Windows overlay for **Star Wars Battlefront II (2017)**. See GPU hotspot temperature, game FPS, generated FPS and displayed FPS together. Run it on its own or use the optional AMD Telemetry plugin to start it with Frosty Mod Manager.

## What the numbers mean

| Counter | What it measures |
| --- | --- |
| GPU hotspot | Junction temperature reported by the Radeon driver through [ADLX](https://github.com/GPUOpen-LibrariesAndSDKs/ADLX). |
| Game FPS | Rate of original frames, excluding generated and repeated frames. |
| Generated FPS | Displayed frames tagged AMD AFMF or Intel XeSS-FG by PresentMon, per second. |
| Displayed FPS | Rate of distinct display events for the selected swap chain. |

A dash means there isn't a usable reading. For example, a driver may omit frame type information. A missing generated FPS reading alone says nothing about whether frame generation is enabled.

## Run the standalone overlay

Use 64-bit Windows with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and the [.NET Framework 4.8 Developer Pack](https://dotnet.microsoft.com/download/dotnet-framework/net48). For hotspot readings you also need a supported Radeon GPU and driver.

1. Clone or download this repository. Open PowerShell in the project folder.
2. Run `.\build.ps1`. This runs the tests, downloads [Intel PresentMon 2.6.0 x64](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.0) and verifies its SHA-256 before building. To use a local copy, run `.\build.ps1 -PresentMon 'D:\Tools\PresentMon-2.6.0-x64.exe'`.
3. Run `artifacts\Battlefront II Telemetry.exe`. Keep `PresentMon.exe` and `PresentMon-LICENSE.txt` beside it.
4. Right-click the tray icon and select **Show on desktop** to check the layout before launching the game. Open **Settings** to choose counters and colors. Press **Alt+T** to move the overlay, then press it again to finish.

If the overlay disappears in exclusive fullscreen, try borderless mode. Frame counters need a running game and access to Windows performance tracing. The overlay and plugin share preferences in `%LOCALAPPDATA%\SWBFII Telemetry\overlay-settings.txt`. Back up that file before experimenting with an existing setup.

## Build the optional Frosty plugin

Point the build at your compatible [Frosty Mod Manager installation](https://github.com/AIMODDERSTUDIO/frosty-bf2-unofficial-releases/releases).

```powershell
.\build.ps1 -FrostyDir 'C:\Program Files\Frosty Mod Manager'
```

The directory must contain FrostyCore.dll, FrostySdk.dll, Microsoft.Web.WebView2.Core.dll and Microsoft.Web.WebView2.Wpf.dll. Use Frosty's **Import Plugin** action for `artifacts\AmdTelemetryPlugin.dll`, restart Frosty and look under **Active Pack → Plugin Tools**. The launcher requires a plugin installation under Program Files.

This source build retains the 1.4.2 plugin identity and uses the 1.4.1 overlay code. If you already use 1.4.2, test in a separate installation. Rebuilt helpers extract into a build-specific directory so they can coexist with the original release files.

## Testing and compatibility

Run `.\build.ps1 -TestOnly` to check frame classification, process and swap chain selection, stale samples and preference handling without downloading PresentMon or installing Frosty.

The earlier packaged plugin was tested on a Radeon RX 7900 XTX. Hardware coverage is limited. A successful source build does not verify live sensor readings. See [Contributing](CONTRIBUTING.md) for the hardware test checklist.

## License

Copyright © 2026 AI Modder Studio. Original code is licensed under [GNU GPL version 3 only](LICENSE) (SPDX `GPL-3.0-only`). PresentMon has its [own MIT license](third-party/PresentMon-LICENSE.txt). The game, Frosty, WebView2 and Radeon drivers are separate dependencies. This is an independent community project.
