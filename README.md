<div align="center">

<img src="docs/banner.svg" alt="speedthree — Native Windows Network Monitor, WFP Firewall and DNS Switcher" width="100%" />

<br />

[![CI](https://github.com/0003-team/speed3/actions/workflows/ci.yml/badge.svg)](https://github.com/0003-team/speed3/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/0003-team/speed3?style=flat-square&color=10B981&label=Download)](https://github.com/0003-team/speed3/releases/latest)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=flat-square)](https://github.com/0003-team/speed3/releases/latest)
[![License: BSD-3-Clause](https://img.shields.io/badge/License-BSD--3--Clause-38BDF8?style=flat-square)](LICENSE)
[![Support](https://img.shields.io/badge/Support-Donate-F43F5E?style=flat-square&logo=heart&logoColor=white)](https://daramet.com/aliziaee1382)

🇬🇧 English · 🇮🇷 [فارسی](README.fa.md)

</div>

---

## Preview

<p align="center">
  <img src="docs/screenshots/en/dashboard-dark.png" alt="speedthree — Live Network Dashboard" width="100%" />
</p>

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/history.png" alt="speedthree — Usage History Analytics" width="100%" /></td>
    <td width="50%"><img src="docs/screenshots/en/dns.png" alt="speedthree — DNS Switcher and Benchmark" width="100%" /></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><img src="docs/screenshots/en/firewall.png" alt="speedthree — WFP Application Firewall" width="82%" /></td>
  </tr>
</table>

---

## Download (No Coding Required)

Download the latest pre-built Windows binary from **[GitHub Releases](https://github.com/0003-team/speed3/releases/latest)**:

| Edition | File | Notes |
| :--- | :--- | :--- |
| **Windows (Installer)** | `speedthree-Setup.exe` | Start Menu shortcut, optional Desktop icon & silent startup, clean Uninstall |
| **Windows (Portable)** | `speedthree-portable.zip` / `speedthree.exe` | Single-file portable edition — zero installation required |
| **Checksums** | `SHA256SUMS.txt` | Verify download integrity |

> **SmartScreen / Antivirus Notice:** Builds are unsigned (no commercial code-signing certificate). Because `speedthree` uses native Windows networking, WFP firewall rules, and DNS APIs, Windows SmartScreen or some antivirus engines may show a false-positive warning. Verify via `SHA256SUMS.txt` or build directly from source using `build.bat`.

---

## Features

- **Live Network Dashboard:** Real-time download/upload speed, dual-line telemetry chart, peak rates, TCP/UDP socket counts, CPU/RAM load, and per-process endpoint list with search and right-click actions.
- **Floating Taskbar Widget:** Compact always-visible speed overlay beside the Windows taskbar.
- **Offline Usage History:** Automatic per-app tracking (`24h / 7d / 30d / lifetime`), single-app view, multi-app comparison, custom date range reports, and CSV export.
- **WFP Application Firewall:** Block or unblock internet access (including loopback) for any `.exe` using kernel-level Windows Filtering Platform rules (requires Administrator).
- **DNS Switcher & Benchmark:** Switch IPv4/IPv6 DNS presets (Cloudflare, Google, Quad9, OpenDNS, Shecan, Radar Game, 403, Electro, Begzar) or custom DNS, run parallel latency benchmarks, test domain resolution, and flush Windows DNS cache.
- **Public IP & Diagnostics:** Inspect public IP, GeoIP location, ISP/ASN, and connection status over HTTPS.
- **GitHub Update Checker:** Checks `0003-team/speed3` releases automatically on startup and on demand from **Settings**.
- **Bilingual & Themeable:** English and Persian UI, Dark and Light themes (DWM dark title bar), single-instance launch, and optional silent Windows startup (`--minimized`).

---

## Build from Source

No NuGet packages or Visual Studio installation required — just Windows `.NET Framework 4.8`:

```bat
build.bat
```

To create a new GitHub Release automatically:

```bash
git tag v2026.12.20
git push origin v2026.12.20
```

---

## Support & Donate

<p align="center">
  <a href="https://daramet.com/aliziaee1382" target="_blank" rel="noopener noreferrer">
    <img src="docs/donate-banner.jpg" alt="Support speedthree" width="100%" />
  </a>
</p>

## Links

<div align="center">

[![Website](https://img.shields.io/badge/Website-speed.ali0003.ir-38BDF8?style=for-the-badge&logo=googlechrome&logoColor=white)](https://speed.ali0003.ir)
[![Telegram](https://img.shields.io/badge/Telegram-zerozerozerotreebot-26A5E4?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/zerozerozerotreebot)
[![Instagram](https://img.shields.io/badge/Instagram-te0003am-E4405F?style=for-the-badge&logo=instagram&logoColor=white)](https://instagram.com/te0003am)
[![Support](https://img.shields.io/badge/Support-Daramet-F43F5E?style=for-the-badge&logo=heart&logoColor=white)](https://daramet.com/aliziaee1382)

</div>

---

## License

Licensed under the **BSD-3-Clause** License — see [LICENSE](LICENSE). Attribution to the original author (`0003`) must be preserved.
