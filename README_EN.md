<div align="center">
  <h1><sub><img src="docs/logo.png" alt="" width="36" height="36" /></sub> XunDrop</h1>

  <p><sub><strong>🇬🇧 English</strong> · <a href="README.md">🇨🇳 简体中文</a></sub></p>

  <p><strong>🎉 Thanks for the support! Stars and feedback keep driving new releases.</strong></p>

  <h2>LAN file transfer — open the browser and start.</h2>

  <h3>Folder sharing, two-way transfers, in-browser media playback, and visitor permission management. One Windows host; phones, computers, and tablets connect without installing anything.</h3>

  <p>Runs on your Windows laptop or desktop; other computers, phones, and tablets on the same LAN access it directly through a browser.</p>

  <p>
    <a href="https://github.com/didi85101/XunDrop/releases/latest">Download</a> ·
    <a href="#get-started">Quick Start</a> ·
    <a href="https://didi85101.github.io/XunDrop/">Manual</a>
  </p>

  <p><sub>English (other languages coming soon)</sub></p>

  <p>
    <img src="https://img.shields.io/badge/build-passing-3fb950?style=flat-square&labelColor=27272a" alt="build status" />
    <img src="https://img.shields.io/github/v/release/didi85101/XunDrop?style=flat-square&labelColor=27272a&color=52525b" alt="latest release" />
    <img src="https://img.shields.io/github/stars/didi85101/XunDrop?style=flat-square&labelColor=27272a&color=52525b" alt="GitHub Stars" />
  </p>
</div>

<p align="center">
  <img src="docs/client.png" alt="XunDrop client main window" width="100%" /><br />
  <sub>Client workspace · dark theme · sharing enabled</sub>
</p>

<p align="center">
  <a href="#downloads"><img src="https://img.shields.io/badge/Download-993f61?style=for-the-badge&logo=github&logoColor=ffffff" alt="Download" height="24" /></a>
  <a href="#get-started"><img src="https://img.shields.io/badge/Quick%20Start-27272a?style=for-the-badge" alt="Quick Start" height="24" /></a>
</p>

<a id="downloads"></a>

## Download

<table>
  <tr>
    <td width="50%" valign="top">
      🪟 <b>Windows</b><br /><br />
      EXE · x64 · portable, double-click to run, no registry changes.<br /><br />
      <a href="https://github.com/didi85101/XunDrop/releases/latest">⬇ Download for Windows</a><br />
      <sub>XunDrop-Windows-x64-V2.7.6-Pro.exe</sub>
    </td>
    <td width="50%" valign="top">
      🍎 <b>macOS</b><br /><br />
      Installer · double-click to run; pick the build in Releases.<br /><br />
      <a href="https://github.com/didi85101/XunDrop/releases/latest">⬇ Download for macOS</a>
    </td>
  </tr>
</table>

<a id="what-you-can-do"></a>

## What you can do

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/shot1.png" alt="Browser shared-folder page" width="100%" /><br />
      <b>Browser-direct sharing</b><br />
      Visitors install no app — scan a QR code or open the link to browse and download the host's shared folders.
    </td>
    <td width="50%" valign="top">
      <img src="docs/shot2.png" alt="Transfer center panel" width="100%" /><br />
      <b>Two-way file transfer</b><br />
      Upload and download files and whole folders; pause, resume, retry, and ZIP-pack for takeaway, with live speed curve and ETA.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/shot3.png" alt="In-browser media player" width="100%" /><br />
      <b>In-browser media playback</b><br />
      Native playback in the page; 0.5–2x speed, Picture-in-Picture, fullscreen, seek thumbnails, and resume memory.
    </td>
    <td width="50%" valign="top">
      <img src="docs/shot4.png" alt="Visitor management panel" width="100%" /><br />
      <b>Visitor &amp; permission management</b><br />
      Folder passwords, member allowlists, admin tiers, removal and blacklist — the host controls access.
    </td>
  </tr>
</table>

- **LAN auto-discovery** — Broadcast detects devices on the network; online status updates in 3–5 seconds; manual IP connection also supported.
- **Cross-device mounting** — Map as a drive on Windows; guides for macOS Finder, Linux GIO, and mobile WebDAV.
- **Sharing &amp; chat** — File links / QR codes, time-limited extraction-code temporary shares; public chat and private file cards.

<a id="platforms"></a>

## Platforms

The host runs on Windows; visitors only need a browser — no app, no account.

<details open>
<summary>🪟 <strong>Windows host</strong> · EXE · portable, no installer</summary>

**Stable · x64**

Windows 10 / 11 x64 · double-click to run, no installer, no registry changes.

```text
Download XunDrop-Windows-x64-V2.7.6-Pro.exe → run → add a folder to share
```

Minimize to the system tray and keep running; supports auto-start on boot, background reconnect, and always-on-top.

<a href="https://github.com/didi85101/XunDrop/releases/latest">Download the latest version →</a>
</details>

<details>
<summary>🌐 <strong>Visitor devices</strong> · browser access · no install</summary>

**PC**: open the share link in Edge / Chrome / Firefox / Safari.

**Phone / tablet**: scan the QR code or enter the link; photos and videos from the gallery upload directly.

No app, no account; files stay on your LAN.
</details>

<details>
<summary>💽 <strong>Mount as a drive</strong> · WebDAV</summary>

**Windows**: select a device and click "Mount as Disk" to map a drive letter through the system mapping interface.

**macOS**: Finder "Connect to Server" / Terminal commands; addresses and guides are shown in the page.

**Linux**: GIO mount command, copied from the page.

**Mobile**: WebDAV address and third-party client guide.
</details>

<a id="get-started"></a>

## Get started

Share a folder to devices on the same LAN in three steps:

1. Open XunDrop, click **Add Folder**, and select one or more folders to share.
2. Set the access password, write switch, and visitor limit; confirm **Sharing enabled**, then copy the share link.
3. Other devices on the same LAN open the link in a browser, enter the password, and can browse, upload, download, and play.

<details>
<summary><strong>Upgrade</strong>: wait for transfers to finish, disconnect mounted drives, exit the old version from the tray, then run the new one; press <code>Ctrl + F5</code> if the browser still shows the old UI.</summary>
</details>

<a id="documentation"></a>

## Documentation

| Need | Start here |
|---|---|
| Quick start | [Manual (GitHub Pages)](https://didi85101.github.io/XunDrop/) · From sharing to receiving |
| File transfer | Upload/download, pause & retry, ZIP pack, transfer-center speed & ETA |
| Preview & playback | Image / PDF / doc preview · native & compatible video, speed & resume |
| Permissions | Folder passwords, member allowlists, admin tiers, removal & blacklist |
| Cross-device mount | WebDAV mapping · macOS / Linux / mobile guides |
| Troubleshooting | Device not found, port unreachable, certificate prompts, HTTP / HTTPS switch |

<a id="team"></a>

## Team

<table>
  <tr>
    <td align="center" width="200">
      <img src="docs/avatar1.png" width="80" height="80" style="border-radius:50%" alt="zhang avatar" /><br />
      <b>zhang</b><br />
      <sub>Core developer · <a href="https://github.com/didi85101?tab=repositories">GitHub</a></sub>
    </td>
    <td align="center" width="200">
      <img src="docs/avatar2.png" width="80" height="80" style="border-radius:50%" alt="Suyiyu avatar" /><br />
      <b>Suyiyu</b><br />
      <sub>Core developer · <a href="https://github.com/didi85101?tab=repositories">GitHub</a></sub>
    </td>
  </tr>
</table>
