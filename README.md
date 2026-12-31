<div align="center">
  <img src="assets/social-preview.png" alt="AegisLock — Unbreakable Windows Focus & Study Lock Engine" width="100%" />

  <br/><br/>

  <h1>AegisLock</h1>
  <p>
    <strong>Unbreakable Windows Focus &amp; Study Lock Engine</strong><br/>
    Real <code>NT AUTHORITY\SYSTEM</code> Windows Service &bull; Engine-level <code>HKLM</code> Multi-Browser Lockdown &bull; Obsidian Glass <strong>EN / العربية RTL</strong> UI &bull; Self-contained WiX v5 <code>.msi</code>
  </p>

  <p>
    <a href="https://github.com/Ayoubvvch/aegislock/releases/latest"><img src="https://img.shields.io/github/v/release/Ayoubvvch/aegislock?style=for-the-badge&color=38bdf8&labelColor=0f172a" alt="Latest Release" /></a>
    <a href="https://github.com/Ayoubvvch/aegislock/releases"><img src="https://img.shields.io/github/downloads/Ayoubvvch/aegislock/total?style=for-the-badge&color=10b981&labelColor=0f172a" alt="Downloads" /></a>
    <a href="https://github.com/Ayoubvvch/aegislock/actions/workflows/build-msi.yml"><img src="https://img.shields.io/github/actions/workflow/status/Ayoubvvch/aegislock/build-msi.yml?style=for-the-badge&label=MSI%20Build&labelColor=0f172a" alt="Build Status" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/github/license/Ayoubvvch/aegislock?style=for-the-badge&color=818cf8&labelColor=0f172a" alt="MIT License" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0ea5e9?style=for-the-badge&labelColor=0f172a" alt="Windows x64" />
    <img src="https://img.shields.io/badge/.NET-8.0%20Self--Contained-6366f1?style=for-the-badge&labelColor=0f172a" alt=".NET 8" />
  </p>

  <p>
    <a href="https://github.com/Ayoubvvch/aegislock/releases/latest"><strong>Download MSI</strong></a> &bull;
    <a href="#-screenshots">Screenshots</a> &bull;
    <a href="#-why-aegislock-beats-cold-turkey">Comparison</a> &bull;
    <a href="#-architecture">Architecture</a> &bull;
    <a href="#-cli--remote-ssh-control">CLI</a> &bull;
    <a href="#-building-from-source">Build</a> &bull;
    <a href="#-العربية">العربية</a>
  </p>
</div>

---

## Screenshots

### Control Center — English (Ready State)
![AegisLock Dashboard EN](docs/screenshots/dashboard-en.png)

### Control Center — العربية (RTL + Active Lock Countdown)
![AegisLock Dashboard Arabic RTL](docs/screenshots/dashboard-ar-locked.png)

<table>
  <tr>
    <td width="50%">
      <strong>Websites &amp; Smart Service Bundles (HKLM Policies)</strong><br/>
      <img src="docs/screenshots/websites-bundles.png" alt="Websites and Smart Bundles" />
    </td>
    <td width="50%">
      <strong>Anti-Bypass Hardening &amp; Unlock Mechanisms</strong><br/>
      <img src="docs/screenshots/hardening-unlock.png" alt="Hardening and Unlock Settings" />
    </td>
  </tr>
</table>

### Session 1 Floating Pill HUD (`AegisLock.Guard.exe`)
![AegisLock Floating Pill HUD](docs/screenshots/guard-hud.png)

---

## Why AegisLock Beats Cold Turkey

| Feature | Cold Turkey | AegisLock |
|---|---|---|
| **Browser blocking mechanism** | Browser extension (easier to disable/bypass) | Engine-level **HKLM Enterprise Policies** across **Chrome, Edge & Brave** (covers Incognito, Guest & DevTools) |
| **Smart CDN/API bundles** | Manual domain guessing | One-click bundles (**YouTube Full** auto-adds `googlevideo.com`, `ytimg.com`, `ggpht.com`, `youtubei.googleapis.com`, `jnn-pa.googleapis.com`, etc.) |
| **Service hardening** | Standard background app | Real `AUTO_START` **`NT AUTHORITY\SYSTEM` Windows Service** with auto-recovery + **Process DACL protection** while locked |
| **Clock-skew tamper defense** | Basic | **Monotonic `TickCount64`** dual-clock check — changing Windows date/time forward cannot unlock early |
| **Tamper-evident state** | Plain local DB | **HMAC-SHA256 signed state** + shadow recovery copy |
| **Unlock friction** | Password / Frozen / Random text | **Procedural Calculus Limits Challenge** (verified exact answers), **PBKDF2 Password (210k iters)**, **Typing Friction**, **Frozen Timer**, exponential cooldown (`30s → 60s → 120s → 300s`) |
| **UI & bilingual support** | Legacy desktop UI | **Obsidian Glass Control Center** (WebView2) + ultra-light WPF **collapsible pill HUD** + native **EN / Arabic RTL** toggle |
| **Installer & upgrades** | Proprietary `.exe` | Clean **WiX v5 `.msi`** with in-place upgrades & anti-uninstall lock guard |
| **Remote SSH / admin safety** | N/A | Strictly targets `SessionId >= 1` — never touches `Session 0` (`sshd`, Tailscale, background services) |
| **License & transparency** | Closed-source, paid Pro | **100% Free & Open Source (MIT)** with reproducible GitHub Actions builds + `SHA256SUMS.txt` |

---

## Key Features

- **Zero-Bypass `SYSTEM` Service (`AegisLock.Service.exe`)**: Auto-starts on boot, auto-restarts on crash (`ServiceConfig`), applies restrictive process DACLs during locks, verifies `HMAC-SHA256` state integrity, and enforces schedules even across reboots.
- **Engine-Level Multi-Browser Lockdown**: Enforces `URLBlocklist = ["*"]` + `URLAllowlist` via `HKLM` enterprise policies for **Chrome**, **Edge**, and **Brave** (disables Incognito, Guest mode, and DevTools while locked) with full backup & clean restoration on unlock.
- **Smart One-Click Website Bundles**: Built-in bundles for **YouTube Full**, **Gemini & AI Studio**, **Google Auth & CDN**, **GitHub**, **Wikipedia**, and **Khan Academy** so modern sites work seamlessly without hunting down hidden CDN/API domains.
- **4 Unlock Modes + Exponential Cooldown**:
  1. **Math Limits Challenge** — procedurally generated analytical calculus limits.
  2. **Master Password** — hashed with `PBKDF2-HMAC-SHA256` (`210,000` iterations, random salt).
  3. **Strict Typing Friction** — paste-disabled text verification.
  4. **Frozen Timer** — unbreakable until the monotonic timer completes.
- **Anti-Uninstall Guard**: Prevents `msiexec` from uninstalling or repairing AegisLock while a focus lock is active.
- **Session 0 Safe**: Kills only unauthorized interactive user apps (`SessionId >= 1`), keeping `sshd`, Tailscale, and critical OS services untouched.
- **Full Bilingual UI (`EN` / `العربية RTL`)**: Switch seamlessly between English (LTR) and Arabic (RTL) inside the Control Center.

---

## Architecture

```text
AegisLock.msi  (C:\Program Files\AegisLock\)
├── service\AegisLock.Service.exe   # NT AUTHORITY\SYSTEM Windows Service (IPC pipe, DACL, schedules, watchdog)
├── guard\AegisLock.Guard.exe       # Lightweight WPF Session 1 Floating Pill HUD + Window Enforcer
├── app\AegisLock.App.exe           # Modern Obsidian Glass Control Center (WPF + WebView2, EN/AR RTL)
└── cli\aegislock-cli.exe           # Admin/SSH rescue CLI & MSI uninstall lock guard
```

Configuration, schedules, audit logs, and tamper-evident lock state live in `C:\ProgramData\AegisLock\` with hardened ACLs (`SYSTEM:F`, `Administrators:F`, `Users:RX`).

---

## Installation

1. Download **`AegisLock-1.0.0-win-x64.msi`** (and optionally `SHA256SUMS.txt`) from [**GitHub Releases**](https://github.com/Ayoubvvch/aegislock/releases/latest).
2. *(Optional)* Verify checksum in PowerShell:
   ```powershell
   Get-FileHash .\AegisLock-1.0.0-win-x64.msi -Algorithm SHA256
   ```
3. Run the `.msi` installer (UAC prompt installs `AegisLockService` and creates Desktop & Start Menu shortcuts). **No separate `.NET 8` runtime installation is required** — everything is self-contained.
4. Launch **AegisLock** from your Desktop.
5. Select or create a profile (**Study + AI + YouTube**, **Pure Exam Mode**, **Deep Coding**), choose your unlock mode, and click **Engage Focus Shield**.

> **Note:** Microsoft Edge WebView2 Evergreen Runtime is pre-installed on Windows 11 and modern Windows 10. If missing, AegisLock provides a one-click download link.
>
> **SmartScreen Notice:** Because this open-source binary is not currently code-signed with a paid EV certificate, Windows SmartScreen may show *"Windows protected your PC"*. Click **More info → Run anyway** (or verify the SHA-256 hash against the GitHub Actions build).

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

Every code push to `main` or tag `v*` runs on `windows-latest` via [GitHub Actions](.github/workflows/build-msi.yml): executes xUnit tests, publishes self-contained `win-x64` binaries, builds the WiX v5 `.msi`, generates `SHA256SUMS.txt`, and publishes a GitHub Release on `v*` tags.

To test or build locally on Windows:

```powershell
git clone https://github.com/Ayoubvvch/aegislock.git
cd aegislock
dotnet restore AegisLock.sln
dotnet test tests/AegisLock.Core.Tests/AegisLock.Core.Tests.csproj -c Release
```

You can also preview the Obsidian Glass UI on **Windows, Linux, or macOS** by opening `src/ui/index.html` directly in any browser (built-in preview state activates automatically).

---

## Contributing & Security

- Contributions, translations, and new smart service bundles are welcome! See [CONTRIBUTING.md](CONTRIBUTING.md).
- To report a lock-bypass or security vulnerability responsibly, see [SECURITY.md](SECURITY.md).
- Found a bug or want a feature? Open an issue via our [Issue Templates](https://github.com/Ayoubvvch/aegislock/issues/new/choose).

---

## العربية

**AegisLock** هو محرك تركيز وحجب مشتتات مجاني ومفتوح المصدر لنظام **Windows 10/11 (x64)**، مبني كخدمة نظام حقيقية (`NT AUTHORITY\SYSTEM`) ومُغلّف في حزمة تثبيت رسمية `.msi` (لا يحتاج تثبيت `.NET 8`).

- **حظر على مستوى محرك المتصفح (`HKLM Enterprise Policies`)** لمتصفحات *Chrome* و*Edge* و*Brave* (يشمل التصفح الخفي والضيف وDevTools) مع استعادة نظيفة 100% بعد فك القفل.
- **حزم خدمات ذكية بضغطة زر** (مثل *YouTube Full* و*Gemini & AI Studio* و*Google Auth & CDN* و*GitHub*).
- **مقاومة عالية للتلاعب:** مؤقت رتيب `TickCount64` ضد تغيير الوقت، توقيع `HMAC-SHA256` لحالة القفل، حماية DACL، ومنع إلغاء التثبيت أثناء القفل.
- **4 أوضاع فك قفل:** تحدي نهايات رياضية، كلمة مرور (`PBKDF2` بـ `210,000` تكرار)، كتابة نص صارم، أو مؤقت مجمّد غير قابل للكسر مع انتظار تصاعدي عند الخطأ.
- **واجهة Obsidian Glass عصرية تدعم العربية (`RTL`) والإنجليزية** + شريط HUD عائم فائق الخفة.
- **التحميل المباشر:** انتقل إلى صفحة [**الإصدارات (Releases)**](https://github.com/Ayoubvvch/aegislock/releases/latest) وحمّل `AegisLock-1.0.0-win-x64.msi`.

---

<div align="center">
  <sub>Released under the <a href="LICENSE">MIT License</a> &copy; 2026 <a href="https://github.com/Ayoubvvch">Ayoubvvch</a></sub>
</div>
