---
name: dotnet-sdk-version-mismatch
description: Tests/dotnet projects target net10.0; machine may only have .NET 9 SDK installed (dotnet-install.sh fails on Windows/MINGW)
metadata:
  type: project
---

`Tests/dotnet/ZenoniaSkills.Tests` and `Tests/dotnet/ZenoniaNet.Tests` target `net10.0` (csproj `TargetFramework`). No `global.json` pins the SDK. Some machines (seen 2026-11-23) only have .NET SDK 9.0.203 installed (`dotnet --list-sdks`), causing `dotnet test` to fail with `NETSDK1045`.

**Why:** user often switches machines (see project CLAUDE.md "Tiếp tục việc cũ"); SDK install state is not guaranteed consistent across them.

**How to apply:** if `dotnet test` fails with NETSDK1045, do NOT treat it as a code/test failure. Install .NET 10 SDK locally without admin:
- `dotnet-install.sh` (official Microsoft script) does NOT detect the OS correctly under Git Bash/MINGW on Windows (`OS name could not be detected: UName = MINGW64_NT...`).
- Instead download `dotnet-install.ps1` and run via `powershell.exe -NoProfile -ExecutionPolicy Bypass -File <path> -Channel 10.0 -InstallDir C:\temp\dotnet10`. Then `export PATH="/c/temp/dotnet10:$PATH"` and `export DOTNET_ROOT="C:\temp\dotnet10"` before running `dotnet test`.
- Expected passing counts as of 2026-11-23 (Monster Card V1, 8 phases done): ZenoniaSkills 698/698, ZenoniaNet 557/557 (+2 pre-existing `FrostHollowLargeMapTests` failures unrelated to any feature work, always ignore those two specifically), server-api vitest 264/264.

See [[monster-card-wager-fix-architecture]] for the feature these counts correspond to.
