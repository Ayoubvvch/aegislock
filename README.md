# AegisLock

**Unbreakable Windows Focus & Study Lock Engine** — packaged as a real enterprise `.msi` installer with a `SYSTEM`-level Windows Service, Session 1 floating HUD, multi-browser `HKLM` policy enforcement, and an Obsidian Glass bilingual UI (`English` & `العربية RTL`).

---

## Why AegisLock Beats Cold Turkey

| Feature | Cold Turkey | AegisLock |
|---|---|---|
| Browser blocking mechanism | Browser extension (easy to disable/bypass) | Engine-level **HKLM Enterprise Policies** across **Chrome, Edge & Brave** (covers Incognito, Guest & DevTools) |
| Smart CDN/API bundles | Manual domain guessing | One-click bundles (**YouTube Full** auto-adds `googlevideo.com`, `ytimg.com`, `ggpht.com`, `youtubei.googleapis.com`, `jnn-pa.googleapis.com`, etc.) |
| Service hardening | Standard background app | Real `AUTO_START` **`NT AUTHORITY\SYSTEM` Windows Service** with auto-recovery + Process DACL protection while locked |
| Clock-skew tamper defense | Basic | **Monotonic `TickCount64`** dual-clock check — changing Windows date/time forward cannot unlock early |
| Tamper-evident state | Plain local DB | **HMAC-SHA256 signed state** + shadow recovery copy |
| Unlock friction | Password / Frozen / Random text | **Procedural Calculus Limits Challenge** (analytical exact integer answers), **PBKDF2 Password (210k iters)**, **Typing Friction**, **Frozen Timer**, exponential cooldown (`30s → 60s → 120s → 300s`) |
| UI & Bilingual support | Legacy desktop UI | **Obsidian Glass Control Center** (WebView2) + ultra-light WPF **collapsible pill HUD** + native **EN / Arabic RTL** toggle |
| Installer & upgrades | Proprietary exe | Clean **WiX v5 `.msi`** with in-place upgrades & anti-uninstall lock guard |
| Remote SSH / Admin safety | N/A | Strictly targets `SessionId >= 1` — never touches `Session 0` (`sshd`, Tailscale, background services) |

---

## Architecture

```
AegisLock.msi (C:\Program Files\AegisLock\)
├── service\AegisLock.Service.exe   # NT AUTHORITY\SYSTEM Windows Service (IPC pipe, DACL, schedules, watchdog)
├── guard\AegisLock.Guard.exe       # Lightweight WPF Session 1 Floating Pill HUD + Window Enforcer
├── app\AegisLock.App.exe           # Modern Obsidian Glass Control Center (WPF + WebView2, EN/AR RTL)
└── cli\aegislock-cli.exe           # Admin/SSH rescue CLI & MSI uninstall lock guard
```

Data & tamper-evident state live in `C:\ProgramData\AegisLock\` with hardened ACLs (`SYSTEM:F`, `Administrators:F`, `Users:RX`).

---

## Installation

1. Download **`AegisLock-1.0.0-win-x64.msi`** from [**GitHub Releases**](https://github.com/Ayoubvvch/aegislock/releases).
2. Run the `.msi` installer (UAC prompt installs the `AegisLockService` Windows Service and creates Desktop & Start Menu shortcuts).
3. Launch **AegisLock** from your Desktop.
4. Pick a profile (**Study + AI + YouTube**, **Pure Exam Mode**, or create your own), configure your unlock mode & master password, and click **Engage Focus Shield**.

> Note: WebView2 Evergreen Runtime is pre-installed on Windows 11 and modern Windows 10. If missing, AegisLock displays a one-click download link.

---

## CLI & Remote SSH Control

```powershell
# Check lock status
"C:\Program Files\AegisLock\cli\aegislock-cli.exe" status

# Lock for 90 minutes using a profile
"C:\Program Files\AegisLock\cli\aegislock-cli.exe" lock 90 study-ai-yt

# Unlock with password
"C:\Program Files\AegisLock\cli\aegislock-cli.exe" unlock --password "<your-password>"

# Emergency unlock (requires elevated Administrator / SYSTEM)
"C:\Program Files\AegisLock\cli\aegislock-cli.exe" unlock --emergency
```

---

## Building from Source

Every push to `main` or tag `v*` automatically runs unit tests, builds self-contained `win-x64` binaries, packages the `.msi` with WiX v5, generates `SHA256SUMS.txt`, and publishes a GitHub Release on `v*` tags via GitHub Actions.
