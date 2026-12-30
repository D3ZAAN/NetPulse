# NetPulse — Network Diagnostic, Router Optimizer & Repair Suite

NetPulse is a native Windows desktop application for diagnosing PC and router connectivity, analyzing router settings and security, fixing common and complex network issues, signing into router/network panels, and exporting clear diagnostic reports.

## Contents

- `NetPulseSetup.exe` — Self-contained Windows GUI installer (embeds `NetPulse.exe` and `netpulse.ico`)
- `NetPulse.exe` — Standalone portable application
- `NetPulse.cs` — Application source code (C# 5.0 / .NET Framework 4.x WinForms)
- `NetPulseSetup.cs` — Installer & uninstaller source code
- `GenerateIcon.ps1` / `netpulse.ico` — Multi-resolution application icon generator and icon file

## Installation

1. Double-click `NetPulseSetup.exe` (installs to `%LocalAppData%\Programs\NetPulse\` without requiring administrator rights).
2. Choose whether to create **Start Menu** and **Desktop** shortcuts, and whether to launch after setup.
3. Click **Install NetPulse** (or **Reinstall / Update** if upgrading an existing installation).
4. To uninstall later, use Windows **Installed Apps** (`NetPulse Network Diagnostics`) or run `NetPulseSetup.exe /uninstall`.

## Features

### 1. Dashboard
- **Health Score Gauge (0–100):** Rates overall connection health as **Healthy**, **Degraded**, or **Critical**.
- **KPI Cards:** Active router gateway ping/loss, internet ping/loss/jitter (`1.1.1.1` / `8.8.8.8`), DNS lookup speed, and public IP via OpenDNS (`myip.opendns.com`).
- **Live Latency Monitor:** Real-time GDI+ sparkline chart plotting router and internet ping latency every 2 seconds.
- **One-Click Actions:** **Run Full Diagnostic**, **Smart Auto-Fix**, and **Open Router Admin**.

### 2. Diagnostics
- **Checks Table:** Adapter/link status, DHCP/APIPA detection, router gateway reachability, router web admin port probe (`80`, `443`, `8080`, `8443`), router brand fingerprinting (TP-Link, Netgear, ASUS, D-Link, Tenda, MikroTik, Huawei, ZTE, FiberHome, Ubiquiti, Mercusys, TOTOLINK, Linksys, Cisco), external ICMP ping, DNS resolution speed, captive-portal DNS hijack check, and Windows/WinHTTP proxy status.
- **Hop-by-Hop Traceroute:** Up to 15 hops to any target IP or domain (default `1.1.1.1`).

### 3. Router Optimizer
- **Router Security & Port Audit:** Checks ports `21` (FTP), `22` (SSH), `23` (Telnet), `53` (DNS), `80` (HTTP), `443` (HTTPS), `1900`/`5000` (UPnP), `7547` (TR-069), `8080`, `8291` (MikroTik WinBox), and `8443` and computes a **0–100 Security Score**.
- **Wi-Fi Channel Congestion Analyzer:** Scans nearby access points via `netsh wlan show networks mode=bssid` and recommends the least-congested **2.4 GHz** (`1`, `6`, `11`) and **5 GHz** channel.
- **Optimal MTU Discovery:** Runs non-fragmented ICMP pings (`DontFragment = true`) from payload `1472` down to `1320` to find the highest fragmentation-free MTU (e.g., `1492` for PPPoE vs. `1500` for Ethernet/DHCP).
- **DNS Speed Benchmark:** Benchmarks TCP/53 latency to **Cloudflare** (`1.1.1.1`), **Google** (`8.8.8.8`), and **Quad9** (`9.9.9.9`).
- **Double NAT / CGNAT Detection:** Inspects initial traceroute hops for RFC1918 Double NAT or `100.64.0.0/10` ISP CGNAT.
- **One-Click Optimizations:** **Apply Optimal MTU**, **Apply Fastest DNS**, **Fix ARP & DHCP Lease**, **Open Router Panel**, and **Copy Plan**.

### 4. Repair Center
Runs targeted commands (requesting UAC elevation only when needed) and displays exact stdout/stderr output in the built-in console:
- **Full Smart Auto-Fix** (progressive repair ladder followed by a re-scan)
- **Flush & Register DNS** (`ipconfig /flushdns`, `ipconfig /registerdns`)
- **Release & Renew IP** (`ipconfig /release`, `ipconfig /renew`)
- **Clear ARP Cache** (`netsh interface ip delete arpcache`)
- **Reset Winsock Catalog** (`netsh winsock reset`)
- **Reset TCP/IP Stack** (`netsh int ip reset`)
- **Switch DNS:** Cloudflare (`1.1.1.1` / `1.0.0.1`), Google (`8.8.8.8` / `8.8.4.4`), or Automatic DHCP
- **Reset System Proxy:** Disables stuck Windows/WinHTTP proxy settings
- **Restart Network Adapter**
- **Reset Windows Firewall** (with confirmation prompt)

### 5. Network Login
- **Router Admin Access:** Uses standard desktop browser headers (`User-Agent`, `Accept`, `Accept-Language`, `Referer`, `Origin`, `Cache-Control`, gzip/deflate) and a persistent `CookieContainer` session jar with TLS 1.0–1.2 support to avoid bot/rejection issues.
- **Auth Modes:** `Auto-Detect`, `HTTP Basic`, `HTTP Digest`, and `HTML Form POST` (auto-extracts `<form action>`, field names, and hidden CSRF/nonce tokens). Credentials remain in memory only and are never written to disk.
- **Detect Login Type:** Inspects headers, cookies, form fields, and flags `403`/`429`, CAPTCHA, or JS challenges without sending your password.
- **App Window Login:** Launches your router interface in a dedicated Microsoft Edge or Google Chrome app window (`--app=...`) for full JavaScript, cookie, and CAPTCHA compatibility.
- **Wi-Fi Scanner & Connect:** Scans nearby Wi-Fi networks, connects to saved profiles via `netsh`, and opens Windows Wi-Fi Settings for new password-protected networks.

### 6. Report
- **Live Report Preview:** Summarizes adapter, IP, router, Wi-Fi, DNS, ping/loss/jitter, detected issues, recommendations, fixes applied, detailed checks, and traceroute hops.
- **Export Options:** **Copy Summary** to clipboard, **Export TXT**, and **Export HTML Report** (styled report that opens directly in your browser).

## Requirements & Notes

- **OS:** Windows 10 or Windows 11 with built-in .NET Framework 4.x.
- **Admin Privileges:** Not required to install or run diagnostics. Windows UAC prompts only when applying system-level fixes (DNS/MTU/DHCP/Winsock/TCP-IP/adapter/firewall).
- **Privacy:** Router passwords and Wi-Fi credentials are never saved to disk by NetPulse.

## Rebuilding from Source

```powershell
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /optimize+ /out:NetPulse.exe /win32icon:netpulse.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll NetPulse.cs
& $csc /nologo /target:winexe /optimize+ /out:NetPulseSetup.exe /win32icon:netpulse.ico /resource:NetPulse.exe,NetPulse.exe /resource:netpulse.ico,netpulse.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll NetPulseSetup.cs
```
