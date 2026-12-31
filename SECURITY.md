# Security Policy

## Supported Versions

| Version | Supported |
| --- | --- |
| `1.x` | :white_check_mark: Active support |

## Scope & Design Principles

AegisLock runs a privileged Windows Service (`NT AUTHORITY\SYSTEM`) to enforce focus locks and browser policies cleanly:

- **No plaintext secrets on disk**: master passwords use `PBKDF2-HMAC-SHA256` (`210,000` iterations) with per-password random salts.
- **Tamper-evident state**: active lock state is signed with `HMAC-SHA256` and protected with a shadow recovery copy.
- **Clean restoration**: browser `HKLM` policies are backed up before locking and restored cleanly upon unlock.
- **Session 0 isolation**: `AegisLock.Service` strictly targets interactive user sessions (`SessionId >= 1`) so remote SSH (`sshd`), Tailscale, and critical OS services are never terminated.

## Reporting a Vulnerability or Bypass

Please **do not** open a public issue for exploitable lock-bypass or privilege-escalation vulnerabilities if it could compromise active users.

1. Use **GitHub Private Vulnerability Reporting** / Security Advisories on this repository if enabled, **or** open a minimal issue requesting private contact without posting exploit steps.
2. Include your Windows version, AegisLock version, and exact reproduction steps.
3. Expected response window: **within 72 hours**.

## Emergency Recovery (Authorized Administrators)

If you are locked out on a machine where you hold elevated Administrator rights, run from an elevated shell or SSH session:

```powershell
"C:\Program Files\AegisLock\cli\aegislock-cli.exe" unlock --emergency
```
