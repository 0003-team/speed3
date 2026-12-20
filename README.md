<div align="center">

# speedthree

A lightweight, native Windows network monitor, per-app usage logger, WFP firewall controller, and DNS switcher built with `.NET Framework 4.8` (WinForms) and zero external dependencies.

[English](README.md) · [فارسی](README.fa.md) · [Releases](https://github.com/0003-team/speed3/releases)

</div>

---

## Download

Go to [GitHub Releases](https://github.com/0003-team/speed3/releases/latest):

- **`speedthree-Setup.exe`** — Standard Windows installer (Start Menu shortcut, optional Desktop icon, optional silent startup, clean Uninstall).
- **`speedthree-portable.zip`** / **`speedthree.exe`** — Single-file portable edition (no installation required).
- **`SHA256SUMS.txt`** — Checksums to verify file integrity.

> **SmartScreen / Antivirus Notice:** Builds are currently unsigned (no commercial code-signing certificate). Because speedthree interacts directly with Windows networking, WFP firewall rules, and DNS settings, Windows SmartScreen or some antivirus engines may show a false-positive warning. You can verify the downloaded file against `SHA256SUMS.txt` or build it directly from source using `build.bat`.

---

## Screenshots

| Live Dashboard | Usage History | WFP Firewall |
| :---: | :---: | :---: |
| ![Dashboard](docs/screenshots/en/dashboard-dark.png) | ![History](docs/screenshots/en/history.png) | ![Firewall](docs/screenshots/en/firewall.png) |

---

## Features

- **Live Network Dashboard:** Real-time download/upload speed, dual-line traffic chart, peak rates, TCP/UDP socket counts, CPU/RAM load, and active per-process endpoint list with search and right-click context actions.
- **Floating Taskbar Widget:** Compact always-visible speed overlay beside the Windows taskbar.
- **Offline Usage History:** Automatic per-app tracking (24h / 7d / 30d / lifetime) using Gregorian calendar storage, single-app view, multi-app comparison, custom date range reports, and CSV export.
- **WFP Application Firewall:** Block or unblock internet access for any `.exe` using Windows Filtering Platform rules (requires Administrator).
- **DNS Switcher & Benchmark:** Switch IPv4/IPv6 DNS presets or custom DNS, prevent IPv6 DNS leaks, run parallel latency benchmarks, test domain resolution, and flush Windows DNS cache.
- **Public IP & Diagnostics:** Inspect public IP, GeoIP location, ISP/ASN, and connection status over HTTPS.
- **GitHub Update Checker:** Checks `0003-team/speed3` releases automatically on startup and on demand from **Settings**.
- **Bilingual & Themeable:** Persian and English UI, Dark and Light themes (including DWM dark title bar), single-instance launch, and optional silent Windows startup (`--minimized`).

---

## Requirements

- Windows 10 or Windows 11
- `.NET Framework 4.8` (included with Windows)
- Administrator privileges are only required for **Firewall rules**, **DNS changes**, **closing active TCP sockets**, and **per-connection TCP EStats speed**.

---

## Build from Source

No NuGet packages or Visual Studio installation are required. Run:

```bat
build.bat
```

This compiles `src\*.cs` with the built-in .NET Framework `csc.exe` (C# 5), embeds `app.manifest` and `logo.ico`, and outputs `speedthree.exe`.

You can also open `speedthree.csproj` in Visual Studio / MSBuild (`.NET Framework 4.8`).

To build the Windows installer locally, install [Inno Setup 6](https://jrsoftware.org/isinfo.php) and run:

```bat
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyAppVersion=2026.12.20 installer\speedthree.iss
```

---

## Creating a GitHub Release

This repository includes `.github/workflows/release.yml` (and `.github/workflows/ci.yml` for push/PR builds). Pushing a tag starting with `v` automatically injects the version, builds `speedthree.exe`, packages `speedthree-portable.zip`, compiles `speedthree-Setup.exe`, generates `SHA256SUMS.txt`, and publishes a GitHub Release:

```bash
git tag v2026.12.20
git push origin v2026.12.20
```

---

## License

Licensed under the **BSD-3-Clause** License — see [LICENSE](LICENSE). Attribution to the original author (`0003`) must be preserved.

---

## Links

- GitHub: https://github.com/0003-team/speed3
- Website: https://speed.ali0003.ir
- Telegram: https://t.me/zerozerozerotreebot
- Instagram: https://instagram.com/te0003am
- Support: https://daramet.com/aliziaee1382
