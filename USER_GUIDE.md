# SecureGateway - User Guide / 用户指南

---

# English Version

## Table of Contents

1. [System Requirements](#1-system-requirements)
2. [Installation](#2-installation)
3. [First Launch & Sign In](#3-first-launch--sign-in)
4. [Main Interface Overview](#4-main-interface-overview)
5. [Home Tab](#5-home-tab)
6. [Servers Tab](#6-servers-tab)
7. [Adding & Editing Servers](#7-adding--editing-servers)
8. [Importing Servers from Share Links](#8-importing-servers-from-share-links)
9. [Connecting to a Server](#9-connecting-to-a-server)
10. [Proxy Modes](#10-proxy-modes)
11. [Settings Tab](#11-settings-tab)
12. [Log Tab](#12-log-tab)
13. [System Tray](#13-system-tray)
14. [Setting Up Your VPS Server](#14-setting-up-your-vps-server)
15. [Troubleshooting](#15-troubleshooting)
16. [Security Notes](#16-security-notes)

---

## 1. System Requirements

- **Operating System:** Windows 10 or Windows 11 (64-bit)
- **Disk Space:** ~200 MB (including v2ray-core)
- **Network:** Active internet connection
- **Account:** A SecureGateway account with `gateway.access` permission

## 2. Installation

### Option A: Install from the Setup Program (recommended)

1. Run `SecureGateway-Setup.exe` from the download your administrator sent you.
2. Accept the defaults. If you don't have administrator rights on the PC, choose **Install for me only** when asked.
3. Launch **SecureGateway** from the Start menu (or the desktop icon, if you ticked it).

Upgrades: run the newer setup file over the existing install; your servers and settings are kept. Uninstall from Windows Settings → Apps like any other program.

### Option A2: Run the Portable Zip

1. Extract the zip to any folder (e.g., `C:\Program Files\SecureGateway\`). Keep `SecureGateway.exe` and the `v2ray-core` folder together — the engine is bundled, nothing else needs to be installed.
2. Double-click `SecureGateway.exe` to launch.

**If Windows refuses to start it:**

- *"Windows protected your PC"* (SmartScreen): click **More info → Run anyway**. This appears for any new, rarely downloaded program and goes away once the build is code-signed.
- *"This app has been blocked by Smart App Control"* (Windows 11): there is no "run anyway" option. Either your administrator must distribute a **signed** build (see the note below), or Smart App Control must be turned off on the PC: **Settings → Privacy & security → Windows Security → App & browser control → Smart App Control settings → Off**. Windows only allows it to be switched off once; it cannot be re-enabled later without reinstalling Windows.

> **Administrator note:** to pass Smart App Control on every employee PC, sign the build with a certificate from a Microsoft-trusted authority (Azure Trusted Signing, or an OV code-signing certificate from DigiCert, Sectigo, etc. — self-signed certificates do not count). Then publish with `.\scripts\build.ps1 -Publish -SignCert C:\path\company.pfx`, which signs both `SecureGateway.exe` and `v2ray-core\v2ray.exe`.

### Option A3: macOS

1. Open `SecureGateway-macos-<arch>.dmg` (choose *arm64* for Apple Silicon Macs, *x64* for Intel Macs) and drag **SecureGateway** to **Applications**.
2. First launch: macOS may say the app *"cannot be opened because the developer cannot be verified"*. Right-click the app in Applications → **Open** → **Open**. This is needed once. (Administrators: sign and notarize the build to avoid this; see the README.)
3. Sign in exactly as on Windows. The first time you click **Connect**, macOS asks for your Mac's administrator password so the app can set the system proxy; this happens once per session.
4. The app lives in the **menu bar** (top-right shield icon) when you close its window. Click the icon to reopen it, or use its menu to connect, disconnect, or quit.

Everything else in this guide applies unchanged: same login, password reset, shared servers, proxy modes and log tab. "Start with Windows" is "Start at login" on macOS.

### Option A4: Android and iPhone

There is no SecureGateway app for phones; the server works with the standard mobile VPN clients, which use the same server link. The phone connects directly with the server credentials, so mobile users do not sign in with their SecureGateway account.

**Android:** install **v2rayNG** (free, [github.com/2dust/v2rayNG](https://github.com/2dust/v2rayNG/releases), also on Google Play) or **Shadowsocks** ([github.com/shadowsocks/shadowsocks-android](https://github.com/shadowsocks/shadowsocks-android/releases)). **iPhone/iPad:** **Shadowrocket** (App Store, paid, needs an Apple ID outside mainland China) or **Streisand**.

1. On a PC or Mac with SecureGateway: **Servers** → select the server → **Share QR**.
2. On the phone, in the VPN app: **＋ → Scan QR code**, and scan the screen. (Or copy the link, send it to the phone and use **Import from clipboard**.)
3. Tap the connect button in the phone app; Android asks once to allow the VPN connection.

**A site blocks the VPN's IP on the phone?** In v2rayNG open **Settings → Routing settings** (设置 → 路由设置): choose the predefined rule **Bypass LAN and mainland China** (绕过局域网及大陆地址) to keep Chinese sites direct, and add any other site to the **Direct** domain list, one per line (`chase.com`). v2rayNG also has **Per-app proxy** under Settings, which lets you exclude a banking app entirely. In Shadowrocket the same lives under **Config → Routing** and the per-site rules in the config editor.

The link contains the server's credentials. Share it only with staff; if it leaks, the administrator regenerates the server password (re-run the server script after deleting its config) and everyone imports the new link.

### Option B: Build from Source

```powershell
# Clone the repository (v2ray-core is included)
git clone <repo-url>
cd custom-ssr

# Build and publish
.\scripts\build.ps1 -Publish

# Run the published executable
.\build\publish\SecureGateway.exe
```

### Directory Structure After Installation

```
SecureGateway/
├── SecureGateway.exe        ← Main application
└── v2ray-core/
    ├── v2ray.exe            ← V2Ray core engine (required)
    ├── geoip.dat
    └── geosite.dat
```

## 3. First Launch & Sign In

When you first launch SecureGateway, you will see the **Sign In** window.

### Sign In

1. Enter your **Email** and **Password**.
2. (Optional) Check **"Remember me"** to save your credentials for next time.
3. Click **"Sign In"**.
   If two-step verification is on for your account, enter the 6-digit code from your authenticator app and click **"Verify"**.
4. If your account has `gateway.access` permission, you will be taken to the main window.

### Sign Up

1. Click the **"Sign Up"** tab at the top of the login window.
2. Enter your **Email**, **Password**, and **Confirm Password**.
3. Click **"Sign Up"**.
4. Check your email for a confirmation link.
5. After confirming your email, return and sign in.

> **Note:** After signing up, an administrator must grant `gateway.access` permission to your account before you can use the app.

### Signing in from a restricted network (e.g. mainland China)

The login server is blocked on some networks. The symptom is **"Cannot reach the login server (The SSL connection could not be established…)"** right after clicking Sign In. This is not a wrong password and does not count toward the lockout. Do this instead:

1. Click **"Can't reach the login server?"** at the bottom of the sign-in screen (it opens automatically after that error).
2. Paste the **server link** (`ss://…` or `vmess://…`) your administrator gave you. If you have signed in on this computer before, leave it empty: the app tries the servers it already knows.
3. Click **Connect through server, then sign in**. The app brings the tunnel up first, checks that the login server answers through it, then signs you in through the tunnel. You land in the main window already connected.

While connected, the app's own traffic to the login server always goes through the tunnel, so syncing shared servers and staying signed in work normally. If you signed in before and your session is still valid, the app starts straight into the main window even while the login server is unreachable; click **Connect** and the session is verified through the tunnel.

### Forgot Password

1. Click **"Forgot password?"** on the sign-in screen. Your browser opens the company reset page at `https://fourthzodiac.com/forgot-password`.
2. Enter your e-mail there and follow the instructions in the e-mail you receive to set a new password.
3. Return to SecureGateway and sign in with the new password. If a saved "Remember me" password is now wrong, clear the Password field and type the new one; ticking "Remember me" again stores it.

The website and the app use the same account, so a password changed on the website works in the app immediately, and vice versa.

> **Administrator note:** the reset is handled by the website (the same Supabase project). Make sure the Supabase **Site URL** (Authentication → URL Configuration) points at `https://fourthzodiac.com` so links in reset e-mails land on your page. The app can also run the whole reset itself (code or link pasted into the login window); to switch to that, set `PasswordResetUrl` to an empty string in `src/SecureGateway.Core/Services/AuthService.cs` and rebuild.

### Session Persistence

- Your session remains active for up to **120 days**.
- If "Remember me" was checked, the app will auto-sign in on next launch.
- Sessions are automatically refreshed when possible.

## 4. Main Interface Overview

The main window has a slim header and four tabs:

```
┌─────────────────────────────────────────────────┐
│  SecureGateway (status dot)      you@co  Sign out │
├─────────────────────────────────────────────────┤
│  Home | Servers | Settings | Log                 │
├─────────────────────────────────────────────────┤
│              Tab content                         │
└─────────────────────────────────────────────────┘
```

- **Status dot** — green when connected, red when not.
- **Sign out** — logs you out and returns to the sign-in screen.

## 5. Home Tab

Everything needed to connect is on one card:

- **Status** — "Not connected", "Connecting…" or "Connected", with details such as the server address underneath.
- **Server** — pick the server to use. It is locked while connected; disconnect to switch. **Test** measures the latency to it.
- **Connect / Disconnect** — the large button. Blue means Connect; the red outline means Disconnect.
- **Latency, Download, Upload, Time** — appear only while connected.

### Routing

The **Routing** card on Home chooses how traffic is routed:

- **Global Proxy** — All internet traffic goes through the VPN (except LAN addresses and your bypass list).
- **Rule-Based** — Mainland-China sites and your bypass list connect directly; everything else goes through the VPN.
- **Direct (No Proxy)** — VPN tunnel is active but system proxy is disabled.

## 6. Servers Tab

The Servers tab lets you manage your server profiles.

### Server List

Each server entry shows:
- **Server Name** — A friendly name you assign.
- **Protocol** — V2Ray or Shadowsocks.
- **Address:Port** — The server's IP/domain and port.
- **Local Ports** — SOCKS5 and HTTP proxy ports (default: 10808 / 10809). If a port is already in use — for example by another Windows user running SecureGateway on the same PC, or by another proxy tool — the app automatically picks the next free port and notes it in the Log tab.
- **Remarks** — Optional notes.

### Toolbar Buttons

| Button | Action |
|--------|--------|
| **+ Add Server** | Opens the server configuration dialog to add a new server |
| **Edit** | Edit the currently selected server |
| **Duplicate** | Create a copy of the selected server |
| **Delete** | Remove the selected server (confirmation required) |
| **Import from Clipboard** | Import a server from a `vmess://` or `ss://` share link |
| **Test All** | Test latency for all servers |

## 7. Adding & Editing Servers

Click **"+ Add Server"** or **"Edit"** to open the Server Configuration dialog.

### General Settings

| Field | Description |
|-------|-------------|
| **Server Name** | A friendly name (e.g., "Tokyo Server") |
| **Address** | Server IP address or domain name |
| **Port** | Server port number |
| **Protocol** | V2Ray or Shadowsocks |

### V2Ray (VMess) Settings

| Field | Description |
|-------|-------------|
| **User ID (UUID)** | The authentication UUID from your V2Ray server |
| **Alter ID** | Usually `0` for modern V2Ray (AEAD) |
| **Security** | Encryption method: `auto`, `aes-128-gcm`, `chacha20-poly1305`, `none`, `zero` |
| **Transport** | Connection transport: `TCP`, `WebSocket`, `HTTP2`, `GRPC` |
| **Path** | WebSocket/HTTP2 path (e.g., `/ws`) |
| **Host** | HTTP host header value |
| **Enable TLS** | Check to enable TLS encryption (recommended) |
| **SNI** | Server Name Indication for TLS (usually your domain) |

### Shadowsocks Settings

| Field | Description |
|-------|-------------|
| **Password** | The Shadowsocks server password |
| **Encryption** | Encryption algorithm: `AES-128-GCM`, `AES-256-GCM`, `ChaCha20-Poly1305`, `XChaCha20-Poly1305` |
| **Plugin** | Optional plugin name (e.g., `obfs-local`) |
| **Plugin Options** | Plugin configuration string |

### Local Ports

| Field | Default | Description |
|-------|---------|-------------|
| **SOCKS5 Port** | 10808 | Local SOCKS5 proxy port |
| **HTTP Port** | 10809 | Local HTTP proxy port |

> **Tip:** Only change local ports if you have a conflict with another application.

### Saving

Click **"Save"** to save the server profile, or **"Cancel"** to discard changes.

## 8. Importing Servers from Share Links

SecureGateway can import servers from standard share link formats:

### Supported Formats

- **V2Ray:** `vmess://` (Base64-encoded JSON)
- **Shadowsocks:** `ss://` (Base64-encoded method:password@host:port)

### How to Import

1. Copy a `vmess://` or `ss://` link to your clipboard.
2. Go to the **Servers** tab.
3. Click **"Import from Clipboard"**.
4. The server will be automatically added to your server list.

## 9. Connecting to a Server

### Quick Connect

1. Go to the **Servers** tab and select a server from the list.
2. Click the large **"Connect"** button in the header bar.
3. The status indicator will turn green when connected.

### What Happens When You Connect

1. The app starts the V2Ray or Shadowsocks engine locally.
2. A local SOCKS5 proxy (port 10808) and HTTP proxy (port 10809) are created.
3. Your Windows system proxy is configured based on the selected proxy mode.
4. All compatible traffic is routed through the VPN tunnel.

### Disconnecting

1. Click the **"Disconnect"** button in the header bar.
2. The local proxy engines are stopped.
3. Windows system proxy settings are restored to their previous state.

## 10. Proxy Modes

| Mode | Behavior | Best For |
|------|----------|----------|
| **Global** | Everything goes through the VPN, except LAN addresses and your bypass list | When you want every site to see the VPN's address |
| **Rule-Based** | Mainland-China sites (`geosite:cn`, `geoip:cn`) and your bypass list connect directly; everything else goes through the VPN | Daily use |
| **Direct** | No system proxy configured (tunnel still active) | Manual proxy configuration in specific apps |

### Changing Proxy Mode

- Use the **Routing** card on the **Home** tab.
- The change takes effect immediately, even while connected (the tunnel restarts for about a second when the routing changes).
- In **Direct** mode, you can still manually configure apps to use `127.0.0.1:10808` (SOCKS5) or `127.0.0.1:10809` (HTTP).

### A site refuses to load or says your IP is not allowed

Some sites block data-centre addresses, which is what the VPS is, or only accept visitors from certain countries: online banking, streaming services, government portals, sites with IP allow-lists. Tell the app to reach those sites directly, with your real address:

1. Open **Settings** → **Sites that bypass the VPN**.
2. Type the site, one per line, for example `chase.com` or `netflix.com`. A domain covers all its subdomains; IP addresses and CIDR ranges such as `203.0.113.0/24` also work. Pasting a full URL is fine.
3. Click anywhere outside the box. The list is saved and applied at once; while connected the tunnel restarts for about a second.

The bypass list applies in Global and Rule-Based modes. If a Chinese site is the one complaining, switching to **Rule-Based** is usually enough, because it already sends all mainland-China sites direct.

## 11. Settings Tab

### Application Settings

| Setting | Description |
|---------|-------------|
| **Start with Windows** | Automatically launch SecureGateway when Windows starts |
| **Language / 语言** | Automatic (follows the system language), English, or 简体中文. Takes effect the next time SecureGateway starts. The Log tab stays in English for support. |
| **Auto-connect on startup** | Automatically connect to the last used server on launch |
| **Minimize to system tray on close** | Closing the window minimizes to tray instead of exiting |

### About

Shows the current app version and supported protocols.

## 12. Log Tab

The Log tab shows real-time connection activity.

- All log entries are displayed in a monospace font with timestamps.
- Click **"Clear Log"** to clear the displayed log.
- Logs are also saved to files at `%APPDATA%\SecureGateway\logs\`.
- Log files are rotated daily and kept for 7 days.

### Log Levels

| Level | Color | Description |
|-------|-------|-------------|
| **Info** | Default | Normal operational messages |
| **Warning** | Yellow | Potential issues that don't prevent operation |
| **Error** | Red | Errors that may affect connectivity |
| **Debug** | Gray | Detailed diagnostic information |

## 13. System Tray

When minimized, SecureGateway sits in the Windows system tray (notification area).

### Tray Icon Actions

- **Double-click** the tray icon to restore the main window.
- **Right-click** the tray icon for a context menu:
  - **Show** — Restore the main window
  - **Connect / Disconnect** — Toggle VPN connection
  - **Exit** — Fully close the application

### Minimize Behavior

- If **"Minimize to system tray on close"** is enabled, clicking the window's X button minimizes to tray.
- To fully exit, right-click the tray icon and select **Exit**.

## 14. Setting Up Your VPS Server

### V2Ray Server (Recommended)

**Quick way (one command):** on a fresh Ubuntu/Debian VPS, upload `scripts/server-setup.sh` and run it as root. It installs V2Ray, generates the UUID, configures VMess over WebSocket, optionally obtains a Let's Encrypt TLS certificate if you pass a domain, and prints a `vmess://` link. Copy that link, then in the app click **Servers → Import from Clipboard**. To make it available to every user, select it and click **Share**.

**From Windows, easiest:** one PowerShell command from the repo folder does the upload and run in a single SSH session (asks for the VPS root password once):

```powershell
.\scripts\deploy-server.ps1 -ServerIp YOUR_SERVER_IP                                   # no TLS
.\scripts\deploy-server.ps1 -ServerIp YOUR_SERVER_IP -Domain vpn.example.com           # with TLS
.\scripts\deploy-server.ps1 -ServerIp YOUR_SERVER_IP -AdminEmail admin@company.com     # + auto-register in Supabase
```

**Or by hand:**

```bash
# On your PC — copy the script to the server (use the IP from your VPS dashboard)
scp scripts/server-setup.sh root@YOUR_SERVER_IP:/root/

# On the server
ssh root@YOUR_SERVER_IP
bash server-setup.sh                   # no TLS
bash server-setup.sh vpn.example.com   # with TLS (recommended; point the DNS A record first)
```

**Fully automatic (server registers itself in Supabase):** give the script your admin login and it publishes the server straight into the `shared_servers` table. Every user's app then shows it on next login or Sync, with no copy/paste at all:

```bash
SG_EMAIL=admin@company.com SG_PASSWORD='your-password' bash server-setup.sh vpn.example.com
```

The account needs the `gateway.admin` permission and the `shared_servers` table must exist (run `scripts/supabase-shared-servers.sql` once in the Supabase SQL editor). Re-running updates the existing row rather than adding a duplicate.

**Zero-touch on Vultr (Startup Script):** so that every new server you create is ready and registered on first boot:

1. Vultr dashboard → **Orchestration → Startup Scripts → Add Startup Script**, type *Boot*.
2. Paste this as the script, filling in your admin login and (optionally) domain:
   ```bash
   #!/bin/bash
   export SG_EMAIL='admin@company.com' SG_PASSWORD='your-password'
   curl -fsSL https://raw.githubusercontent.com/zheng-collab/custom-ssr/claude/windows-vpn-app-mPjrB/scripts/server-setup.sh \
     -o /root/server-setup.sh && bash /root/server-setup.sh > /root/server-setup.log 2>&1
   ```
3. When deploying a new instance (Ubuntu 22.04 or 24.04), pick that Startup Script under *Additional Features*.
4. About two minutes after the instance boots, open SecureGateway and click **Sync**. The server is there. If not, check `/root/server-setup.log` on the instance.

The Startup Script stores your admin password in Vultr; use a dedicated admin account whose only permission is `gateway.admin`, not your personal login.

**Manual way** (what the script does, step by step):

1. **Provision a VPS** — Any Linux VPS works (Ubuntu 22.04 recommended). Providers: Vultr, DigitalOcean, Linode, etc.

2. **Install V2Ray on the server:**
   ```bash
   bash <(curl -L https://raw.githubusercontent.com/v2fly/fhs-install-v2ray/master/install-release.sh)
   ```

3. **Generate a UUID:**
   ```bash
   v2ray uuid
   ```

4. **Edit server config** (`/usr/local/etc/v2ray/config.json`):
   ```json
   {
     "inbounds": [{
       "port": 443,
       "protocol": "vmess",
       "settings": {
         "clients": [{ "id": "YOUR-UUID", "alterId": 0 }]
       },
       "streamSettings": {
         "network": "ws",
         "wsSettings": { "path": "/ws" },
         "security": "tls",
         "tlsSettings": {
           "certificates": [{
             "certificateFile": "/path/to/fullchain.pem",
             "keyFile": "/path/to/privkey.pem"
           }]
         }
       }
     }],
     "outbounds": [{ "protocol": "freedom" }]
   }
   ```

5. **Start the service:**
   ```bash
   systemctl enable v2ray && systemctl start v2ray
   ```

6. **In SecureGateway**, add a server with:
   - Address: Your VPS IP
   - Port: 443
   - Protocol: V2Ray
   - User ID: Your UUID
   - Transport: WebSocket
   - Path: `/ws`
   - TLS: Enabled

### Shadowsocks Server

> The app supports Shadowsocks with AEAD ciphers (aes-256-gcm, chacha20-ietf-poly1305). It does **not** support ShadowsocksR (SSR), an abandoned fork with a different wire protocol.

**Quick way (one command), Debian 11/12 or Ubuntu:** upload `scripts/shadowsocks-setup.sh` and run it as root, or from Windows:

```powershell
.\scripts\deploy-server.ps1 -ServerIp YOUR_SERVER_IP -Shadowsocks
.\scripts\deploy-server.ps1 -ServerIp YOUR_SERVER_IP -Shadowsocks -AdminEmail admin@company.com   # + auto-register in Supabase
```

It installs the latest `shadowsocks-rust` server as a static binary from GitHub (no distro packages, so it also works on end-of-life releases such as Debian 11 whose apt repositories have gone away), generates a strong password, sets up a hardened systemd service, enables BBR, opens the firewall port, starts the service and prints an `ss://` link for **Servers → Import from Clipboard**. Set `PORT=443` or `METHOD=chacha20-ietf-poly1305` in the environment to change defaults. Re-running keeps the existing password.

**Manual way:**

1. **Install on your VPS:**
   ```bash
   apt install shadowsocks-libev
   ```

2. **Edit config** (`/etc/shadowsocks-libev/config.json`):
   ```json
   {
     "server": "0.0.0.0",
     "server_port": 8388,
     "password": "your-strong-password",
     "method": "aes-256-gcm",
     "timeout": 300,
     "fast_open": true,
     "mode": "tcp_and_udp"
   }
   ```

3. **Start:**
   ```bash
   systemctl enable shadowsocks-libev && systemctl start shadowsocks-libev
   ```

4. **In SecureGateway**, add a server with:
   - Address: Your VPS IP
   - Port: 8388
   - Protocol: Shadowsocks
   - Password: your-strong-password
   - Encryption: AES-256-GCM

## 15. Troubleshooting

### Cannot sign in

| Problem | Solution |
|---------|----------|
| "Access denied" | Your account needs `gateway.access` permission. Contact your administrator. |
| "Invalid credentials" | Check your email and password. Use "Forgot password?" if needed. |
| "Connection error" | Check your internet connection. The Supabase backend may be temporarily unavailable. |

### Cannot connect to server

| Problem | Solution |
|---------|----------|
| App won't open at all (Smart App Control / SmartScreen) | See "If Windows refuses to start it" under Installation. |
| "VPN engine missing" / "v2ray-core not found" | Either the download was incomplete (WinRAR reports a checksum error on `v2ray.exe` when extracting the zip; common for large GitHub downloads from China) or antivirus quarantined the engine. Re-download `SecureGateway-Setup.exe`, compare its size with the release page or its hash with `SHA256SUMS.txt` (`Get-FileHash SecureGateway-Setup.exe` in PowerShell), and reinstall. For antivirus, restore the file from quarantine and add the install folder to the exclusions. |
| Engine fails to start | Ensure the `v2ray-core` folder from the release package is still next to `SecureGateway.exe` (re-extract the package if it was moved or deleted by antivirus). On Windows 11 with Smart App Control, `v2ray.exe` must be signed too; an unsigned engine is blocked silently. |
| Connection timeout | Verify the server address, port, and that the server is running. |
| TLS handshake failure | Check that TLS settings (SNI, certificates) match your server configuration. |
| Port conflict | Handled automatically — the app picks the next free port and logs it. Check the Log tab if you configured another app to use 127.0.0.1:10808 manually. |

### System proxy not working

| Problem | Solution |
|---------|----------|
| Websites still accessible after connecting | Switch proxy mode from "Direct" to "Global". |
| Some apps bypass the proxy | Some apps don't respect system proxy settings. Configure them manually to use `127.0.0.1:10808` (SOCKS5). |
| Proxy not restored / browser has no internet after the VPN stops | Click Settings → Fix internet; see "Browser has no internet after the VPN stops" below. |

### General issues

| Problem | Solution |
|---------|----------|
| App won't start | Ensure only one instance is running (check Task Manager). |
| High latency | Try a different server or transport (WebSocket often performs better than TCP). |
| Logs show errors | Check the Log tab for detailed error messages. Log files are in `%APPDATA%\SecureGateway\logs\`. |

### Browser has no internet after the VPN stops ("Fix internet")

**Why it happens.** While connected, SecureGateway points the computer's proxy setting at the local VPN engine. If the engine stops unexpectedly (after sleep, a network change, or antivirus interference), or the app is ended abruptly (Task Manager, a crash, a power cut, a forced Windows Update restart), that setting can be left behind, pointing at an engine that no longer exists. The browser then cannot open any page.

**What the app does on its own (from v1.0.9).**
- **Engine stops:** the proxy setting is switched off at once, so the browser works again, and the app reconnects once by itself. Home shows "The VPN engine stopped unexpectedly. Internet settings were restored…". If it stops again within two minutes, it does not keep retrying; click Connect.
- **Every start:** the app checks for and undoes a setting left by the previous run, even after a crash or power cut. Your own proxy settings from before connecting, such as a company proxy, come back exactly.
- **While connected:** every 15 seconds it checks that the engine still answers, and releases the proxy if it does not.
- **Uninstall:** the leftover setting is removed too.

**If it still happens.** Open SecureGateway and click **Settings → Fix internet**, or right-click the tray icon (menu bar on macOS) and choose **Fix internet**. The app disconnects, switches the leftover setting off and confirms. Click Connect when you want the VPN again.

**If the app will not open.**
- **Windows:** Settings → Network & internet → Proxy → Manual proxy setup → turn off **Use a proxy server**. Or paste this into PowerShell (no admin needed). It only switches off a proxy that points at this computer, never a company proxy:
  ```powershell
  $k='HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings'; if ((Get-ItemProperty $k).ProxyServer -like '127.0.0.1:*') { Set-ItemProperty $k ProxyEnable 0; Remove-ItemProperty $k ProxyServer }; 'fixed'
  ```
- **macOS:** System Settings → Network → your network (Wi-Fi or Ethernet) → Details → Proxies → turn off Web proxy (HTTP), Secure web proxy (HTTPS) and SOCKS proxy.

## 16. Security Notes

- **Use TLS** — Always enable TLS for V2Ray connections to prevent traffic inspection.
- **Strong Passwords** — Use passwords of 16+ characters for Shadowsocks.
- **Proxy Cleanup** — System proxy settings are automatically restored when disconnecting. If the app crashes, manually check Windows proxy settings.
- **Credential Storage** — "Remember me" credentials are encrypted with Windows DPAPI (user-scope). Session tokens are stored as JSON files.
- **Single Instance** — The app enforces single-instance mode to prevent port conflicts.
- **Local Only** — Proxy listeners bind to `127.0.0.1` only (not accessible from other devices on your network).

---
---

# 中文版

## 目录

1. [系统要求](#1-系统要求)
2. [安装](#2-安装)
3. [首次启动与登录](#3-首次启动与登录)
4. [主界面概览](#4-主界面概览)
5. [主页（Home）](#5-主页home)
6. [服务器页](#6-服务器页)
7. [添加与编辑服务器](#7-添加与编辑服务器)
8. [通过分享链接导入服务器](#8-通过分享链接导入服务器)
9. [连接服务器](#9-连接服务器)
10. [代理模式](#10-代理模式)
11. [设置页](#11-设置页)
12. [日志页](#12-日志页)
13. [系统托盘](#13-系统托盘)
14. [配置 VPS 服务器](#14-配置-vps-服务器)
15. [常见问题排查](#15-常见问题排查)
16. [安全须知](#16-安全须知)

---

## 1. 系统要求

- **操作系统：** Windows 10 或 Windows 11（64位）
- **磁盘空间：** 约 200 MB（含 v2ray-core）
- **网络：** 可用的互联网连接
- **账户：** 拥有 `gateway.access` 权限的 SecureGateway 账户

## 2. 安装

### 方式 A：通过安装程序安装（推荐）

1. 运行管理员发给您的 `SecureGateway-Setup.exe`。
2. 按默认选项安装。如果您在该电脑上没有管理员权限，在询问时选择**仅为我安装**。
3. 从开始菜单（或勾选后生成的桌面图标）启动 **SecureGateway**。

升级：直接运行新版本的安装程序覆盖安装，服务器列表和设置会保留。卸载：像其他程序一样在 Windows 设置 → 应用 中卸载。

### 方式 A2：运行免安装压缩包

1. 将压缩包解压到任意文件夹（如 `C:\Program Files\SecureGateway\`）。请保持 `SecureGateway.exe` 与 `v2ray-core` 文件夹在同一目录——引擎已内置，无需额外安装任何软件。
2. 双击 `SecureGateway.exe` 启动。

**如果 Windows 拒绝启动：**

- *"Windows 已保护你的电脑"*（SmartScreen）：点击**更多信息 → 仍要运行**。任何新的、下载量少的程序都会出现此提示，程序经过代码签名后即不再出现。
- *"Smart App Control 已阻止此应用"*（Windows 11）：没有"仍要运行"选项。要么由管理员分发**已签名**的版本（见下方说明），要么在该电脑上关闭 Smart App Control：**设置 → 隐私和安全性 → Windows 安全中心 → 应用和浏览器控制 → Smart App Control 设置 → 关闭**。Windows 只允许关闭一次，之后无法重新开启，除非重装系统。

> **管理员注意：** 要让应用在所有员工电脑上通过 Smart App Control，需使用微软信任的证书颁发机构签发的证书对程序进行签名（Azure Trusted Signing，或 DigiCert、Sectigo 等机构的 OV 代码签名证书——自签名证书无效）。然后使用 `.\scripts\build.ps1 -Publish -SignCert C:\path\company.pfx` 发布，该命令会同时签名 `SecureGateway.exe` 和 `v2ray-core\v2ray.exe`。

### 方式 A3：macOS

1. 打开 `SecureGateway-macos-<架构>.dmg`（Apple 芯片的 Mac 选择 *arm64*，Intel 芯片的 Mac 选择 *x64*），将 **SecureGateway** 拖入 **应用程序** 文件夹。
2. 首次启动时，macOS 可能提示 *"无法打开，因为无法验证开发者"*。在"应用程序"中右键点击该应用 → **打开** → **打开**，只需操作一次。（管理员：对构建进行签名和公证即可避免此提示，详见 README。）
3. 登录方式与 Windows 完全相同。首次点击 **Connect（连接）** 时，macOS 会要求输入本机管理员密码，以便应用设置系统代理；每次会话只需输入一次。
4. 关闭窗口后，应用会驻留在**菜单栏**（右上角的盾牌图标）。点击图标可重新打开窗口，或通过其菜单连接、断开或退出。

本手册的其他内容同样适用：登录、密码重置、共享服务器、代理模式和日志页均与 Windows 版一致。Windows 版的"Start with Windows"在 macOS 上对应"Start at login（登录时启动）"。

### 方式 A4：Android 与 iPhone

手机端没有单独的 SecureGateway 应用，但服务器可以直接配合标准的手机 VPN 客户端使用，链接完全相同。手机直接使用服务器凭据连接，因此手机用户无需登录 SecureGateway 账号。

**Android：** 安装 **v2rayNG**（免费，[github.com/2dust/v2rayNG](https://github.com/2dust/v2rayNG/releases)，Google Play 也有）或 **Shadowsocks**（[github.com/shadowsocks/shadowsocks-android](https://github.com/shadowsocks/shadowsocks-android/releases)）。**iPhone/iPad：** **Shadowrocket**（App Store 付费，需要非中国大陆区的 Apple ID）或 **Streisand**。

1. 在装有 SecureGateway 的电脑上：**Servers（服务器）** → 选中服务器 → **Share QR（分享二维码）**。
2. 在手机的 VPN 应用中：**＋ → 扫描二维码**，对准电脑屏幕扫描。（或复制链接发到手机，使用 **从剪贴板导入**。）
3. 在手机应用中点击连接；Android 会提示一次是否允许 VPN 连接。

**手机上某网站提示 IP 受限？** 在 v2rayNG 打开 **设置 → 路由设置**：预定义规则选 **绕过局域网及大陆地址**，国内网站就会直连；其他需要直连的网站加到 **直连域名** 列表，每行一个（如 `chase.com`）。v2rayNG 的设置里还有 **分应用代理**，可以把银行 App 整个排除在 VPN 之外。Shadowrocket 对应的是 **配置 → 路由** 以及配置编辑器中的按站点规则。

该链接包含服务器凭据，只能分享给公司员工。如有泄露，请管理员重新生成服务器密码（删除服务器配置后重新运行安装脚本），然后所有人重新导入新链接。

### 方式 B：从源码编译

```powershell
# 克隆仓库（已包含 v2ray-core）
git clone <仓库地址>
cd custom-ssr

# 编译并发布
.\scripts\build.ps1 -Publish

# 运行发布的可执行文件
.\build\publish\SecureGateway.exe
```

### 安装后的目录结构

```
SecureGateway/
├── SecureGateway.exe        ← 主程序
└── v2ray-core/
    ├── v2ray.exe            ← V2Ray 核心引擎（必需）
    ├── geoip.dat
    └── geosite.dat
```

## 3. 首次启动与登录

首次启动 SecureGateway 时，将显示**登录窗口**。

### 登录

1. 输入您的**邮箱**和**密码**。
2. （可选）勾选**"记住我"**，下次启动时自动填入凭据。
3. 点击**"Sign In"（登录）**。
4. 如果您的账户拥有 `gateway.access` 权限，将进入主窗口。

### 注册

1. 点击登录窗口顶部的**"Sign Up"（注册）**标签。
2. 输入**邮箱**、**密码**和**确认密码**。
3. 点击**"Sign Up"（注册）**。
4. 检查邮箱中的确认链接。
5. 确认邮箱后，返回登录。

> **注意：** 注册后，管理员需要为您的账户授予 `gateway.access` 权限，您才能使用该应用。

### 在受限网络（如中国大陆）登录

部分网络会屏蔽登录服务器，表现为点击 Sign In 后立即提示 **"Cannot reach the login server (The SSL connection could not be established…)"**。这不是密码错误，也不会计入锁定次数。请按以下步骤操作：

1. 点击登录界面底部的 **"Can't reach the login server?"（无法连接登录服务器？）**（出现上述错误后会自动展开）。
2. 粘贴管理员提供的**服务器链接**（`ss://…` 或 `vmess://…`）。如果这台电脑之前登录过，可以留空：应用会尝试已保存的服务器。
3. 点击 **Connect through server, then sign in（先连接服务器，再登录）**。应用会先建立隧道，确认登录服务器可以通过隧道访问，再通过隧道完成登录。进入主界面时已处于连接状态。

连接期间，应用自身访问登录服务器的流量始终走隧道，因此同步共享服务器、保持登录状态都能正常工作。如果之前登录过且会话仍有效，即使登录服务器暂时无法访问，应用也会直接进入主界面；点击 **Connect（连接）** 后会通过隧道验证会话。

### 忘记密码

1. 在登录界面点击**"Forgot password?"（忘记密码？）**。浏览器会打开公司的密码重置页面 `https://fourthzodiac.com/forgot-password`。
2. 在网页中输入您的邮箱，按收到的邮件中的说明设置新密码。
3. 回到 SecureGateway，使用新密码登录。如果"记住我"保存的旧密码已失效，清空密码框后输入新密码；再次勾选"记住我"即可保存新密码。

网站与应用使用同一个账号，在网站上修改的密码在应用中立即生效，反之亦然。

> **管理员注意：** 密码重置由网站（同一个 Supabase 项目）处理。请确认 Supabase 的 **Site URL**（Authentication → URL Configuration）指向 `https://fourthzodiac.com`，使重置邮件中的链接落在您的页面上。应用本身也支持在登录窗口内完成整个重置流程（粘贴重置码或链接）；如需切换，将 `src/SecureGateway.Core/Services/AuthService.cs` 中的 `PasswordResetUrl` 设为空字符串并重新编译即可。

### 会话保持

- 登录会话最长有效期为 **120 天**。
- 如果勾选了"记住我"，下次启动将自动登录。
- 会话在可能的情况下会自动刷新。

## 4. 主界面概览

主窗口由一个简洁的顶部栏和四个标签页组成：

```
┌──────────────────────────────────────────────────┐
│  SecureGateway（状态圆点）      邮箱   Sign out     │
├──────────────────────────────────────────────────┤
│  Home | Servers | Settings | Log                  │
├──────────────────────────────────────────────────┤
│                标签页内容                          │
└──────────────────────────────────────────────────┘
```

- **状态圆点** — 已连接为绿色，未连接为红色。
- **Sign out（退出登录）** — 登出并返回登录界面。

## 5. 主页（Home）

连接所需的一切都在一张卡片上：

- **状态** — "Not connected（未连接）"、"Connecting…（连接中）"或"Connected（已连接）"，下方显示服务器地址等详情。
- **Server（服务器）** — 选择要使用的线路。连接时不能切换，需先断开。**Test** 测量延迟。
- **Connect / Disconnect** — 大按钮。蓝色为连接，红色边框为断开。
- **Latency、Download、Upload、Time** — 仅在连接后显示。

### 路由（Routing）

主页上的 **Routing** 卡片用于选择流量路由方式：

- **Global Proxy（全局代理）** — 所有网络流量都通过 VPN（局域网地址和"绕过列表"除外）。
- **Rule-Based（规则模式）** — 中国大陆网站和"绕过列表"中的网站直连，其余流量通过 VPN。
- **Direct（直连模式）** — VPN 隧道保持活跃，但不配置系统代理。

## 6. 服务器页

服务器页用于管理您的服务器配置。

### 服务器列表

每个服务器条目显示：
- **服务器名称** — 您指定的友好名称。
- **协议** — V2Ray 或 Shadowsocks。
- **地址:端口** — 服务器 IP/域名和端口号。
- **本地端口** — SOCKS5 和 HTTP 代理端口（默认：10808 / 10809）。如果端口已被占用（例如同一台电脑上另一个 Windows 用户也在运行 SecureGateway，或其他代理软件），应用会自动选择下一个可用端口，并在日志标签页中记录。
- **备注** — 可选的说明文字。

### 工具栏按钮

| 按钮 | 功能 |
|------|------|
| **+ Add Server（添加服务器）** | 打开服务器配置对话框，添加新服务器 |
| **Edit（编辑）** | 编辑当前选中的服务器 |
| **Duplicate（复制）** | 创建选中服务器的副本 |
| **Delete（删除）** | 删除选中的服务器（需确认） |
| **Import from Clipboard（从剪贴板导入）** | 从 `vmess://` 或 `ss://` 分享链接导入服务器 |
| **Test All（测试全部）** | 测试所有服务器的延迟 |

## 7. 添加与编辑服务器

点击 **"+ Add Server"** 或 **"Edit"** 打开服务器配置对话框。

### 通用设置

| 字段 | 说明 |
|------|------|
| **Server Name（服务器名称）** | 友好名称（如"东京服务器"） |
| **Address（地址）** | 服务器 IP 地址或域名 |
| **Port（端口）** | 服务器端口号 |
| **Protocol（协议）** | V2Ray 或 Shadowsocks |

### V2Ray（VMess）设置

| 字段 | 说明 |
|------|------|
| **User ID (UUID)** | V2Ray 服务器的认证 UUID |
| **Alter ID** | 现代 V2Ray (AEAD) 通常填 `0` |
| **Security（加密方式）** | `auto`、`aes-128-gcm`、`chacha20-poly1305`、`none`、`zero` |
| **Transport（传输方式）** | `TCP`、`WebSocket`、`HTTP2`、`GRPC` |
| **Path（路径）** | WebSocket/HTTP2 路径（如 `/ws`） |
| **Host（主机头）** | HTTP 主机头值 |
| **Enable TLS（启用 TLS）** | 勾选以启用 TLS 加密（推荐） |
| **SNI** | TLS 的服务器名称指示（通常为您的域名） |

### Shadowsocks 设置

| 字段 | 说明 |
|------|------|
| **Password（密码）** | Shadowsocks 服务器密码 |
| **Encryption（加密算法）** | `AES-128-GCM`、`AES-256-GCM`、`ChaCha20-Poly1305`、`XChaCha20-Poly1305` |
| **Plugin（插件）** | 可选的插件名称（如 `obfs-local`） |
| **Plugin Options（插件选项）** | 插件配置字符串 |

### 本地端口

| 字段 | 默认值 | 说明 |
|------|--------|------|
| **SOCKS5 Port（SOCKS5 端口）** | 10808 | 本地 SOCKS5 代理端口 |
| **HTTP Port（HTTP 端口）** | 10809 | 本地 HTTP 代理端口 |

> **提示：** 仅在与其他应用冲突时才需要修改本地端口。

### 保存

点击 **"Save"（保存）** 保存服务器配置，或点击 **"Cancel"（取消）** 放弃更改。

## 8. 通过分享链接导入服务器

SecureGateway 支持从标准分享链接格式导入服务器：

### 支持的格式

- **V2Ray：** `vmess://`（Base64 编码的 JSON）
- **Shadowsocks：** `ss://`（Base64 编码的 method:password@host:port）

### 导入步骤

1. 将 `vmess://` 或 `ss://` 链接复制到剪贴板。
2. 进入**服务器**页。
3. 点击 **"Import from Clipboard"（从剪贴板导入）**。
4. 服务器将自动添加到您的服务器列表中。

## 9. 连接服务器

### 快速连接

1. 进入**服务器**页，从列表中选择一个服务器。
2. 点击顶部栏的 **"Connect"（连接）** 大按钮。
3. 连接成功后状态指示灯变为绿色。

### 连接时发生了什么

1. 应用在本地启动 V2Ray 或 Shadowsocks 引擎。
2. 创建本地 SOCKS5 代理（端口 10808）和 HTTP 代理（端口 10809）。
3. 根据选定的代理模式配置 Windows 系统代理。
4. 所有兼容的流量通过 VPN 隧道路由。

### 断开连接

1. 点击顶部栏的 **"Disconnect"（断开）** 按钮。
2. 本地代理引擎停止运行。
3. Windows 系统代理设置恢复到之前的状态。

## 10. 代理模式

| 模式 | 行为 | 适用场景 |
|------|------|----------|
| **Global（全局）** | 除局域网地址和"绕过列表"外，所有流量都通过 VPN | 希望所有网站都看到 VPN 地址时 |
| **Rule-Based（规则）** | 中国大陆网站（`geosite:cn`、`geoip:cn`）和"绕过列表"直连，其余流量通过 VPN | 日常使用 |
| **Direct（直连）** | 不配置系统代理（隧道仍然活跃） | 在特定应用中手动配置代理 |

### 切换代理模式

- 在**主页（Home）**的 **Routing** 卡片中切换。
- 即使在连接状态下，更改也会立即生效（路由变化时隧道会重启约一秒）。
- 在**直连**模式下，您仍然可以手动将应用配置为使用 `127.0.0.1:10808`（SOCKS5）或 `127.0.0.1:10809`（HTTP）。

### 某个网站打不开，或提示"您所在地区 / IP 不允许访问"

有些网站会屏蔽数据中心地址（VPS 就是数据中心），或只允许特定国家访问：网上银行、视频网站、政务网站、设置了 IP 白名单的系统等。可以让这些网站不走 VPN、直接用您的真实地址访问：

1. 打开 **Settings（设置）** → **Sites that bypass the VPN（绕过 VPN 的网站）**。
2. 每行输入一个网站，例如 `chase.com`、`netflix.com`。填域名会自动包含其所有子域名；也可以填 IP 地址或网段（如 `203.0.113.0/24`）；直接粘贴完整网址也可以。
3. 点击输入框外的任意位置，列表立即保存并生效；已连接时隧道会重启约一秒。

绕过列表在全局和规则两种模式下都有效。如果是国内网站打不开，通常只需切换到 **Rule-Based（规则模式）**，它已经让所有中国大陆网站直连。

## 11. 设置页

### 应用设置

| 设置 | 说明 |
|------|------|
| **Start with Windows（开机启动）** | Windows 启动时自动运行 SecureGateway |
| **Auto-connect on startup（启动时自动连接）** | 启动后自动连接上次使用的服务器 |
| **Minimize to system tray on close（关闭时最小化到托盘）** | 关闭窗口时最小化到系统托盘而非退出 |

### 关于

显示当前应用版本和支持的协议。

## 12. 日志页

日志页显示实时的连接活动记录。

- 所有日志条目以等宽字体显示，带有时间戳。
- 点击 **"Clear Log"（清除日志）** 清除显示的日志。
- 日志同时保存在 `%APPDATA%\SecureGateway\logs\` 目录下。
- 日志文件按天轮转，保留 7 天。

### 日志级别

| 级别 | 颜色 | 说明 |
|------|------|------|
| **Info（信息）** | 默认 | 正常运行消息 |
| **Warning（警告）** | 黄色 | 不影响运行的潜在问题 |
| **Error（错误）** | 红色 | 可能影响连接的错误 |
| **Debug（调试）** | 灰色 | 详细的诊断信息 |

## 13. 系统托盘

最小化时，SecureGateway 显示在 Windows 系统托盘（通知区域）。

### 托盘图标操作

- **双击**托盘图标可恢复主窗口。
- **右键**托盘图标显示上下文菜单：
  - **Show（显示）** — 恢复主窗口
  - **Connect / Disconnect（连接/断开）** — 切换 VPN 连接
  - **Exit（退出）** — 完全关闭应用

### 最小化行为

- 如果启用了**"关闭时最小化到托盘"**，点击窗口的 X 按钮会最小化到托盘。
- 要完全退出，右键托盘图标选择 **Exit（退出）**。

## 14. 配置 VPS 服务器

### V2Ray 服务器（推荐）

**快速方式（一条命令）：** 在全新的 Ubuntu/Debian VPS 上，将 `scripts/server-setup.sh` 上传到服务器并以 root 身份运行。脚本会安装 V2Ray、生成 UUID、配置 VMess over WebSocket，若传入域名还会自动申请 Let's Encrypt TLS 证书，最后输出一个 `vmess://` 链接。复制该链接，在应用中点击 **服务器 → 从剪贴板导入**。若要让所有用户都能使用，选中该服务器后点击 **共享**。

**在 Windows 上最简单的方式：** 在仓库目录下运行一条 PowerShell 命令，通过一次 SSH 会话完成上传和执行（只需输入一次 VPS root 密码）：

```powershell
.\scripts\deploy-server.ps1 -ServerIp 服务器IP                                   # 不启用 TLS
.\scripts\deploy-server.ps1 -ServerIp 服务器IP -Domain vpn.example.com           # 启用 TLS
.\scripts\deploy-server.ps1 -ServerIp 服务器IP -AdminEmail admin@company.com     # 并自动注册到 Supabase
```

**或手动操作：**

```bash
# 在您的电脑上——将脚本复制到服务器（IP 见 VPS 控制面板）
scp scripts/server-setup.sh root@服务器IP:/root/

# 在服务器上
ssh root@服务器IP
bash server-setup.sh                   # 不启用 TLS
bash server-setup.sh vpn.example.com   # 启用 TLS（推荐；请先将域名 A 记录指向服务器）
```

**全自动（服务器自行注册到 Supabase）：** 向脚本提供管理员账号，它会把服务器直接写入 `shared_servers` 表。所有用户的应用在下次登录或点击"同步"时即可看到，无需任何复制粘贴：

```bash
SG_EMAIL=admin@company.com SG_PASSWORD='您的密码' bash server-setup.sh vpn.example.com
```

该账号需要 `gateway.admin` 权限，且 `shared_servers` 表必须已存在（在 Supabase SQL 编辑器中运行一次 `scripts/supabase-shared-servers.sql`）。重复运行会更新现有记录，不会产生重复项。

**Vultr 零接触部署（Startup Script）：** 让每台新建的服务器在首次启动时自动完成配置并注册：

1. Vultr 控制面板 → **Orchestration → Startup Scripts → Add Startup Script**，类型选 *Boot*。
2. 粘贴以下脚本，填入您的管理员账号和（可选的）域名：
   ```bash
   #!/bin/bash
   export SG_EMAIL='admin@company.com' SG_PASSWORD='您的密码'
   curl -fsSL https://raw.githubusercontent.com/zheng-collab/custom-ssr/claude/windows-vpn-app-mPjrB/scripts/server-setup.sh \
     -o /root/server-setup.sh && bash /root/server-setup.sh > /root/server-setup.log 2>&1
   ```
3. 部署新实例（Ubuntu 22.04 或 24.04）时，在 *Additional Features* 中选择该 Startup Script。
4. 实例启动约两分钟后，打开 SecureGateway 点击**同步**，服务器即会出现。若未出现，请查看实例上的 `/root/server-setup.log`。

Startup Script 会将管理员密码保存在 Vultr 中；请使用一个仅拥有 `gateway.admin` 权限的专用管理账号，而非您的个人账号。

**手动方式**（脚本所执行的步骤）：

1. **购买 VPS** — 任何 Linux VPS 均可（推荐 Ubuntu 22.04）。供应商：Vultr、DigitalOcean、Linode 等。

2. **在服务器上安装 V2Ray：**
   ```bash
   bash <(curl -L https://raw.githubusercontent.com/v2fly/fhs-install-v2ray/master/install-release.sh)
   ```

3. **生成 UUID：**
   ```bash
   v2ray uuid
   ```

4. **编辑服务器配置**（`/usr/local/etc/v2ray/config.json`）：
   ```json
   {
     "inbounds": [{
       "port": 443,
       "protocol": "vmess",
       "settings": {
         "clients": [{ "id": "您的UUID", "alterId": 0 }]
       },
       "streamSettings": {
         "network": "ws",
         "wsSettings": { "path": "/ws" },
         "security": "tls",
         "tlsSettings": {
           "certificates": [{
             "certificateFile": "/证书路径/fullchain.pem",
             "keyFile": "/证书路径/privkey.pem"
           }]
         }
       }
     }],
     "outbounds": [{ "protocol": "freedom" }]
   }
   ```

5. **启动服务：**
   ```bash
   systemctl enable v2ray && systemctl start v2ray
   ```

6. **在 SecureGateway 中**添加服务器：
   - 地址：您的 VPS IP
   - 端口：443
   - 协议：V2Ray
   - User ID：您的 UUID
   - 传输方式：WebSocket
   - 路径：`/ws`
   - TLS：启用

### Shadowsocks 服务器

> 应用支持使用 AEAD 加密的 Shadowsocks（aes-256-gcm、chacha20-ietf-poly1305）。**不支持** ShadowsocksR（SSR）——那是一个已停止维护的分支，协议并不兼容。

**快速方式（一条命令），适用于 Debian 11/12 或 Ubuntu：** 上传 `scripts/shadowsocks-setup.sh` 并以 root 运行，或在 Windows 上：

```powershell
.\scripts\deploy-server.ps1 -ServerIp 服务器IP -Shadowsocks
.\scripts\deploy-server.ps1 -ServerIp 服务器IP -Shadowsocks -AdminEmail admin@company.com   # 并自动注册到 Supabase
```

脚本会从 GitHub 安装最新的 `shadowsocks-rust` 静态二进制服务端（不依赖发行版软件包，因此在 Debian 11 等已停止支持、apt 软件源已下线的系统上同样可用）、生成强密码、创建加固的 systemd 服务、启用 BBR、开放防火墙端口、启动服务，并输出一个 `ss://` 链接，可在应用中通过 **服务器 → 从剪贴板导入**。可通过环境变量 `PORT=443` 或 `METHOD=chacha20-ietf-poly1305` 修改默认值。重复运行会保留原有密码。

**手动方式：**

1. **在 VPS 上安装：**
   ```bash
   apt install shadowsocks-libev
   ```

2. **编辑配置**（`/etc/shadowsocks-libev/config.json`）：
   ```json
   {
     "server": "0.0.0.0",
     "server_port": 8388,
     "password": "您的强密码",
     "method": "aes-256-gcm",
     "timeout": 300,
     "fast_open": true,
     "mode": "tcp_and_udp"
   }
   ```

3. **启动服务：**
   ```bash
   systemctl enable shadowsocks-libev && systemctl start shadowsocks-libev
   ```

4. **在 SecureGateway 中**添加服务器：
   - 地址：您的 VPS IP
   - 端口：8388
   - 协议：Shadowsocks
   - 密码：您的强密码
   - 加密：AES-256-GCM

## 15. 常见问题排查

### 无法登录

| 问题 | 解决方案 |
|------|----------|
| "Access denied"（访问被拒绝） | 您的账户需要 `gateway.access` 权限，请联系管理员。 |
| "Invalid credentials"（凭据无效） | 检查邮箱和密码。如需要，使用"忘记密码"功能。 |
| "Connection error"（连接错误） | 检查网络连接。Supabase 后端可能暂时不可用。 |

### 无法连接服务器

| 问题 | 解决方案 |
|------|----------|
| 应用完全无法打开（Smart App Control / SmartScreen） | 参见"安装"一节中的"如果 Windows 拒绝启动"。 |
| "VPN engine missing" / "v2ray-core not found" | 要么下载不完整（解压 ZIP 时 WinRAR 提示 `v2ray.exe` 校验和错误；在国内下载 GitHub 大文件时很常见），要么杀毒软件隔离了引擎。请重新下载 `SecureGateway-Setup.exe`，核对文件大小与发布页一致，或在 PowerShell 中用 `Get-FileHash SecureGateway-Setup.exe` 与发布页的 `SHA256SUMS.txt` 对比，然后重新安装。若是杀毒软件，请从隔离区还原并把安装目录加入排除项。 |
| 引擎启动失败 | 确保发布包中的 `v2ray-core` 文件夹仍与 `SecureGateway.exe` 在同一目录（若被移动或被杀毒软件删除，请重新解压发布包）。在开启 Smart App Control 的 Windows 11 上，`v2ray.exe` 也必须签名，否则会被静默阻止。 |
| 连接超时 | 验证服务器地址、端口，确认服务器正在运行。 |
| TLS 握手失败 | 检查 TLS 设置（SNI、证书）是否与服务器配置匹配。 |
| 端口冲突 | 自动处理——应用会选择下一个可用端口并记录在日志中。如果您手动将其他应用配置为使用 127.0.0.1:10808，请查看日志标签页确认实际端口。 |

### 系统代理不工作

| 问题 | 解决方案 |
|------|----------|
| 连接后仍可正常访问网站 | 将代理模式从"直连"切换为"全局"。 |
| 某些应用绕过代理 | 部分应用不遵循系统代理设置，需手动配置使用 `127.0.0.1:10808`（SOCKS5）。 |
| 断开后代理未恢复 / 浏览器上不了网 | 点击 设置 → 修复网络，见下方"VPN 停止后浏览器上不了网"。 |

### 一般问题

| 问题 | 解决方案 |
|------|----------|
| 应用无法启动 | 确保只有一个实例在运行（检查任务管理器）。 |
| 延迟过高 | 尝试不同的服务器或传输方式（WebSocket 通常比 TCP 性能更好）。 |
| 日志显示错误 | 查看日志页的详细错误信息。日志文件在 `%APPDATA%\SecureGateway\logs\` 目录。 |

### VPN 停止后浏览器上不了网（修复网络）

**原因：** 连接时，SecureGateway 会把电脑的代理设置指向本机的 VPN 引擎。如果引擎意外停止（电脑睡眠后、网络切换、杀毒软件拦截），或程序被强行结束（任务管理器、死机、断电、Windows 更新强制重启），这个设置可能遗留下来，而它指向的引擎已经不存在，浏览器就打不开任何网页。

**程序会自动处理（v1.0.9 起）：**
- **引擎停止时：** 立即关闭代理设置，浏览器马上恢复上网，并自动重新连接一次。主页会显示"VPN 引擎意外停止。网络设置已恢复……"。两分钟内再次停止则不再自动重试，请点击"连接"。
- **每次启动时：** 检查并清除上次遗留的设置，即使上次是死机或断电。连接前您原来的代理设置（例如公司代理）会被原样恢复。
- **连接期间：** 每 15 秒检查引擎是否仍在响应，没有响应就释放代理设置。
- **卸载时：** 同样会清除遗留设置。

**如果仍然遇到：** 打开 SecureGateway，点击 **设置 → 修复网络（Fix internet）**，或右键托盘图标（macOS 为菜单栏图标）选择 **修复网络**。程序会断开 VPN、关闭遗留设置并提示完成。需要 VPN 时再点击"连接"。

**程序打不开时：**
- **Windows：** 设置 → 网络和 Internet → 代理 → 手动设置代理 → 关闭 **使用代理服务器**。或在 PowerShell（无需管理员）中粘贴下面一行，它只会关闭指向本机的代理，不会影响公司代理：
  ```powershell
  $k='HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings'; if ((Get-ItemProperty $k).ProxyServer -like '127.0.0.1:*') { Set-ItemProperty $k ProxyEnable 0; Remove-ItemProperty $k ProxyServer }; 'fixed'
  ```
- **macOS：** 系统设置 → 网络 → 当前网络（Wi-Fi 或以太网）→ 详细信息 → 代理 → 关闭网页代理（HTTP）、安全网页代理（HTTPS）和 SOCKS 代理。

## 16. 安全须知

- **使用 TLS** — V2Ray 连接请务必启用 TLS，防止流量被检测。
- **强密码** — Shadowsocks 密码建议 16 个字符以上。
- **代理清理** — 断开连接时系统代理设置会自动恢复。如果应用异常退出，请手动检查 Windows 代理设置。
- **凭据存储** — "记住我"功能使用 Windows DPAPI（用户级别）加密存储凭据。会话令牌以 JSON 文件形式保存。
- **单实例** — 应用强制单实例运行，防止端口冲突。
- **仅本地监听** — 代理仅监听 `127.0.0.1`，网络上的其他设备无法访问。

---

*SecureGateway v1.0.0 — Enterprise VPN Client*
