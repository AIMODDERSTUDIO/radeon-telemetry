# Reporting a security concern

Please keep sensitive details out of public issues and pull requests.

1. Open the repository's [Security page](https://github.com/AIMODDERSTUDIO/radeon-telemetry/security). If **Report a vulnerability** is available, use it to contact the maintainers privately.
2. If that option is missing, [request a private reporting channel](https://github.com/AIMODDERSTUDIO/radeon-telemetry/issues/new?title=Private%20reporting%20channel%20requested). Use only the title. Wait for a private channel before sharing details.

In private, include the affected commit or version, Windows version, standalone or plugin mode, observed impact and the smallest safe reproduction. Remove account information, tokens, local paths and player names. Avoid sending executables, raw traces or memory dumps.

## Scope

Please identify whether the concern involves the overlay, how the build retrieves PresentMon, or how the Frosty adapter starts its helper. For a dependency issue, include the version so it can be routed to its upstream maintainer.

Use the current main branch as the reference for fixes. A report against an earlier package is still useful if you can identify its version. No fixed response time or backport schedule is promised.

## Checking a build

The [build script](build.ps1) checks the PresentMon executable against a pinned SHA-256 even when you supply a local copy. If verification fails, stop and check the download against the [upstream release](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.0). Keep the check enabled.
