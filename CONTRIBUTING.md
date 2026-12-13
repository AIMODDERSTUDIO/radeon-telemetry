# Contributing

Run `.\build.ps1 -TestOnly` on Windows before sending a change. Add a small synthetic case in `tests` for changes to frame counting or settings. Keep the standalone build usable without Frosty.

## Hardware checks

1. Record Windows version, GPU, driver, display mode and frame generation setting.
2. Check the tray preview, move the overlay with Alt+T and restart to verify the position and selected counters.
3. Launch Battlefront II and compare the counters with a trusted reference. If supported, repeat with frame generation enabled. Record missing readings separately from zero values.
4. Close the game and check for stale readings. Exit the overlay and check that its PresentMon session stops.
5. For adapter changes, try both manual and automatic startup in an isolated Frosty installation. Check the settings dialog in light and dark themes.

Report what you expected, what happened and which checks you ran. Remove private paths, account names and player identifiers from screenshots and logs. Keep binaries, game files, private host code and unredacted captures out of pull requests.
