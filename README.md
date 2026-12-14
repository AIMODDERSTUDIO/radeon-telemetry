# Radeon Telemetry

See how many frames **Star Wars Battlefront II (2017)** renders, how many frame generation adds, and how many reach the display. This Windows overlay also shows Radeon GPU hotspot temperature. Run it on its own or start it with the optional AMD Telemetry plugin for Frosty Mod Manager.

![Horizontal overlay showing a 72 °C hotspot, 83 game FPS, 79 generated FPS and 162 displayed FPS](docs/overlay.png)

*Sample readings from the settings preview. Your results depend on the driver and display mode.*

[Build for Windows](#build-for-windows) · [Frosty plugin](#optional-frosty-plugin) · [Test results](docs/VERIFICATION.md) · [Changes](CHANGELOG.md) · [Roadmap](ROADMAP.md)

## Build for Windows

This repository distributes source. Start with 64-bit Windows, the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and the [.NET Framework 4.8 Developer Pack](https://dotnet.microsoft.com/download/dotnet-framework/net48). Hotspot readings require a supported Radeon GPU and driver.

1. [Download the source ZIP](https://github.com/AIMODDERSTUDIO/radeon-telemetry/archive/refs/heads/main.zip) and extract it, or clone the repository.
2. Open PowerShell in the folder containing `build.ps1`. Run the two commands below.
3. Right-click **AMD Telemetry Plugin** in the Windows notification area. Select **Show on desktop** to check the layout before opening the game.

```powershell
.\build.ps1
& '.\artifacts\Battlefront II Telemetry.exe'
```

The build runs both tests, downloads [Intel PresentMon 2.6.0 x64](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.0) and checks its SHA-256. To use an existing download, run `.\build.ps1 -PresentMon 'D:\Tools\PresentMon-2.6.0-x64.exe'`. Keep the overlay executable, `PresentMon.exe` and `PresentMon-LICENSE.txt` together.

## Set up the overlay

Open **Settings** from the tray menu. Choose a horizontal row or a stack and turn on the counters you want. Press **Alt+T** to move the running overlay and press it again to finish.

![Settings window with counter switches, color controls, background opacity and a live sample preview](docs/settings.png)

The plugin and standalone overlay share `%LOCALAPPDATA%\SWBFII Telemetry\overlay-settings.txt`. Back up that file before testing another build.

| Counter | How to read it |
| --- | --- |
| Hotspot | Radeon junction temperature reported through [ADLX](https://github.com/GPUOpen-LibrariesAndSDKs/ADLX). |
| Game FPS | Original frames per second, excluding generated and repeated frames. |
| Generated FPS | Displayed frames per second tagged AMD AFMF or Intel XeSS-FG by PresentMon. |
| Displayed FPS | Distinct display events per second for the selected swap chain. |

**Why is there a dash?** A dash means the reading is unavailable. Some drivers omit frame type information, so a dash under Generated FPS cannot tell you whether frame generation is on. Frame counters need a running game and access to Windows performance tracing. If the overlay disappears in exclusive fullscreen, try borderless mode.

## Optional Frosty plugin

Use a compatible [Frosty Mod Manager installation](https://github.com/AIMODDERSTUDIO/frosty-bf2-unofficial-releases/releases) under Program Files. Replace the example directory with the folder containing `FrostyCore.dll`, `FrostySdk.dll`, `Microsoft.Web.WebView2.Core.dll` and `Microsoft.Web.WebView2.Wpf.dll`.

```powershell
.\build.ps1 -FrostyDir 'C:\Program Files\Frosty Mod Manager'
```

In Frosty, choose **Import Plugin**, select `artifacts\AmdTelemetryPlugin.dll`, then restart Frosty. Open **Active Pack → Plugin Tools**. The source build shares the 1.4.2 plugin identity with the earlier package and embeds overlay 1.4.1. If you already use 1.4.2, use a separate installation for testing.

## Help verify a driver or report a problem

The earlier packaged plugin was tested on a Radeon RX 7900 XTX. [See what has been verified](docs/VERIFICATION.md) and [share a hardware result](CONTRIBUTING.md#hardware-checks). To run the synthetic checks without Frosty, the game or a PresentMon download, use `.\build.ps1 -TestOnly`.

[Report a bug](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues/new?template=bug_report.md) · [Contribute](CONTRIBUTING.md) · [Report a security concern](SECURITY.md)

## Related project

For mod packs, [Project Cinder](https://github.com/AIMODDERSTUDIO/Project-Cinder) is a separate Windows tool from AI Modder Studio for comparing load orders and spotting shared assets in Battlefront II.

## License

Copyright © 2026 AI Modder Studio. Original code is licensed under [GNU GPL version 3 only](LICENSE) (SPDX `GPL-3.0-only`). PresentMon has its [own MIT license](third-party/PresentMon-LICENSE.txt). The game, Frosty, WebView2 and Radeon drivers are separate dependencies. This is an independent community project.
