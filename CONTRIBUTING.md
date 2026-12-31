# Contributing to AegisLock

Thanks for your interest in improving **AegisLock**! Contributions, bug reports, smart service bundles, translations, and bypass fixes are all welcome.

## Project Structure

- `src/AegisLock.Core/` — Shared domain models, policy engine, `HMAC-SHA256` / `PBKDF2` helpers, schedule evaluator, math limits generator, and smart bundles.
- `src/AegisLock.Service/` — `NT AUTHORITY\SYSTEM` Windows Service (IPC named pipe, DACL hardening, watchdog, monotonic `TickCount64` timer).
- `src/AegisLock.Guard/` — Ultra-lightweight WPF Session 1 floating pill HUD & unlock dialog.
- `src/AegisLock.App/` — Obsidian Glass Control Center (`WPF + WebView2`) hosting `src/ui/`.
- `src/AegisLock.Cli/` — Admin/SSH rescue CLI and WiX uninstall guard.
- `src/ui/` — Bilingual (`EN` / `AR RTL`) frontend assets (`index.html`, `styles.css`, `app.js`).
- `installer/Package.wxs` — WiX v5 `.msi` installer definition.
- `tests/AegisLock.Core.Tests/` — xUnit test suite.

## Local Development

Prerequisites:
- Windows 10/11 (x64)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Optional: WiX Toolset v5 (`dotnet tool install --global wix --version 5.0.2`) to build the `.msi` locally.

```powershell
git clone https://github.com/Ayoubvvch/aegislock.git
cd aegislock
dotnet restore AegisLock.sln
dotnet test tests/AegisLock.Core.Tests/AegisLock.Core.Tests.csproj -c Release
```

## UI Preview Without Windows

You can open `src/ui/index.html` directly in any Chromium/Firefox browser. It automatically loads a built-in preview state so you can iterate on layout, RTL styling, and interactions cross-platform.

## Pull Request Guidelines

1. Keep PRs focused and well-scoped.
2. Add or update xUnit tests in `tests/AegisLock.Core.Tests/` for core logic changes (domains, bundles, schedules, crypto, limits generator).
3. Verify both **English (`LTR`)** and **Arabic (`RTL`)** when modifying `src/ui/`.
4. Never commit personal passwords, SIDs, machine paths, or credentials.
5. Make sure `dotnet test` passes in CI (`windows-latest`).
