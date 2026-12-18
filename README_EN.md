<p align="center"><img src="docs/xundrop-en.png" alt="XunDrop 3.0.2 Pro • Local file sharing for Windows, macOS and the web" width="100%" /></p>

<p align="center"><a href="README.md">简体中文</a>　 · 　<a href="https://github.com/didi85101/XunDrop/releases/latest"><strong>Download</strong></a>　 · 　<a href="https://didi85101.github.io/XunDrop/en.html">User guide</a>　 · 　<a href="#quick-start">Quick start</a>　 · 　<a href="#troubleshooting">Troubleshooting</a></p>

https://github.com/user-attachments/assets/15f13739-b687-4f33-acab-3b7e4fd8898e

<p align="center"><sub>XunDrop　 · 　00:40　 · 　1080p　　 <a href="https://didi85101.github.io/XunDrop/en.html#film">Watch in the guide ↗</a></sub></p>

## Quick start

Share a folder from your computer and let teammates browse it on their phones. To hand off an entire project to one person, send the folder in private chat.

1. **Start the host.** Run XunDrop on Windows or Mac. Set a password and choose access permissions before adding a folder. Use read-only access for review copies.
2. **Join from another device.** Connect to the same local network. Scan the QR code or open the full link in a browser. Desktop users can select the host under Shared Devices.
3. **Test with a photo.** Open it on your phone, or upload it to a writable folder. Check Transfer Center before quitting the host.

<details open>
<summary><strong>Install and upgrade</strong></summary>

**Do recipients need the app?** — Open the host link in a browser for ordinary downloads. Choose the desktop client to host files, mount drives regularly or send projects over the browser chat limit.

**Windows setup** — Use the x64 release with .NET Framework 4.8 and Microsoft Edge WebView2 Runtime. Start the EXE and allow local access on a trusted network.

**Mac setup** — Use the Apple Silicon build. macOS 14 or later is recommended. Open XunDrop.app, allow local network access and find Host Console in the File menu.

**Before upgrading** — Finish transfers, save temporary attachments and disconnect mounted drives. Quit the old app from the tray or menu bar before launching the new build.

**Verify the upgrade** — Check the displayed version, startup path, shared roots and permissions. Reload browser clients and test an upload, download and private transfer.

</details>

<details open>
<summary><strong>Your first share</strong></summary>

**Start the host** — Launch XunDrop on Windows or Mac. In Host Console, set a password and choose whether guests can write. Adding a folder can publish it immediately, so try an empty folder first.

**Connect a device** — Copy the entire address from Host Console, including the protocol, port and path. Open it on the other device or scan the QR code. Desktop users can also select a host under Shared Devices.

**Try a transfer** — Download a test file. If uploads are enabled, send a photo back and check the host folder. Changes to shared files affect the originals.

**Keep the host awake** — On Windows, double-click the tray icon to restore the window. On Mac, use the menu bar or Dock. Quitting the app or putting the host to sleep interrupts access.

</details>

## 01　File workspace

Switch between local folders and shared devices. Scan thumbnails to pick the right clip, then switch to the list to compare dates and sizes.

<p align="center"><img src="docs/shot1.png" alt="Browse shared folders and change the view" width="100%" /></p>

<details open>
<summary><strong>Find and organize files</strong></summary>

**Navigate** — Select a breadcrumb to go up a level. Collapse sidebar groups to save space. Removing a favorite or recent location removes only the shortcut.

**Search and sort** — Search accessible subfolders, filter by file type and sort by name, size, date or type. List view makes it easier to compare sizes and dates.

**Resize icons** — Switch to large icons to browse thumbnails. Drag the slider from 65% to 165%, or select Reset to return to 100%.

**Check for changes** — The header shows disk capacity and available space. The folder updates when files change. You can also refresh the listing without leaving the workspace.

**Select and edit** — Select several items or drag a selection box. Right-click, use the dots menu or long-press on mobile to see available actions. Open the background menu for folder actions.

**Undo or recover** — Undo is available for some create, copy, move and rename operations. Check the Windows host’s Recycle Bin for regular deletions. Permanent deletion skips it.

</details>

## 02　Batch transfers

Drop a project onto a destination folder. Track progress while you work, then open the downloaded copy or reveal it in its local folder.

<p align="center"><img src="docs/shot2.png" alt="Check the current speed and estimated time remaining" width="671" /></p>

<details open>
<summary><strong>Transfer Center</strong></summary>

**Upload files and folders** — Select files or a whole folder. On supported browsers you can drop items directly onto a destination folder to preserve the hierarchy.

**Upload phone photos** — Open a writable location and choose photos or use the file picker. Download cloud-only originals to your phone first. Keep the browser in the foreground.

**Choose a destination** — Select Download and choose a local folder in the desktop app. For browser folder downloads, use a supported browser and grant access to an ordinary subfolder. Check incomplete items if any names are blocked.

**Track a job** — Open Transfer Center for progress, bytes, speed and estimated time. Under Completed, Open launches the saved item and Open Folder reveals its location.

**Pause and retry** — Pause, resume or cancel supported jobs. Closing the panel lets transfers continue. Reloading the tab can interrupt them. The tab retains up to 80 recent jobs. Check already saved files before retrying.

</details>

## 03　Chat and folder transfers

Use public chat for team updates. For a private handoff, choose a contact and send a folder. The recipient can accept items individually or choose a destination for the whole batch. Browser chat allows **5 GiB per file or top-level folder**. Use the desktop app for larger projects.

<p align="center"><img src="docs/shot3.png" alt="Review conversations and the transfer queue" width="100%" /></p>

<details open>
<summary><strong>Private transfers</strong></summary>

**Send a project** — Choose Send Files or Send Folder, or drop content into a conversation. Stay connected while the invitation is pending. Images may include thumbnails before acceptance.

**Save received files** — Choose a default local folder in Host Console. Accept uses that location and Save As lets you choose another. Browser users must grant access when prompted.

**Handle several items** — Use Accept All, Save All As or Cancel All. You can also cancel one item. Closing the transfer panel hides it without stopping the queue.

**Browser chat limit** — The 5 GiB limit applies per file or top-level folder. A folder containing two 3 GiB files needs the desktop app. Check available space before accepting.

**Offline and public chat** — Where supported, the host temporarily stores offline attachments for known contacts and files sent to public chat. Save important items before the host quits.

**Notifications and history** — Enable automatic chat pop-ups if desired. Click the page once to allow sound. A private contact note stays local. Filter Chat History by image, file or folder.

**Recall and clear** — Recall your own message to leave a notice in the conversation. Clearing history affects your local view. Neither action erases copies already saved by someone else.

</details>

<details open>
<summary><strong>Sharing and chat</strong></summary>

**Links and QR codes** — Select an item and open Share. Copy its link or generate a QR code. The recipient still needs network access and the original permissions.

**Temporary downloads** — Set an expiry in minutes, a download count and an optional access code. These limits apply only to the temporary ZIP link. Restarting the host invalidates the link.

**Chat cards** — Choose an online recipient in Share and send a card to chat. The recipient can open the shared location or download the item. Enter sends a message and Shift + Enter adds a line.

</details>

## 04　Media playback

Preview original footage, hover over the timeline to find a scene and resume where you left off. Picture-in-picture is available in supported browsers.

<p align="center"><img src="docs/shot4.png" alt="Preview a scene on the timeline" width="100%" /></p>

<details open>
<summary><strong>Preview and playback</strong></summary>

**Photos and documents** — Step through images in the current results. The browser handles PDF files. Word previews extract text from DOCX, DOCM and DOTX. Code, logs and subtitle previews show the first 512 KB.

**Play the original** — Playback starts with the original media. Codec support varies by device and browser. Press Play if the browser blocks autoplay.

**Compatibility mode** — If decoding fails, check Media Properties. A host with compatible processing tools can offer 360p or 540p video. Processing speed depends on the host.

**Resume playback** — The browser remembers up to 80 positions. Choose Start Over to reset a position. Very short and nearly finished sessions are skipped. Changing the address, device or browser storage may reset progress.

**Player controls** — Click to pause or resume and double-click for full screen. Move the pointer to see controls and the full title. Controls hide after two seconds. Try timeline previews, 0.5× to 2× speed or picture-in-picture where supported.

**Keyboard shortcuts** — Space toggles playback. Left and Right skip ten seconds. Up and Down adjust volume.

</details>

## 05　Host Console

Keep original footage read-only and enable uploads in a separate folder. Set visitor limits, protect individual items and review activity by device.

<p align="center"><img src="docs/shot5.png" alt="Manage access and shared folders in Host Console" width="100%" /></p>

<details open>
<summary><strong>Roles and permissions</strong></summary>

**Host** — Manage sharing, folders, passwords, visitor limits and roles. Only the host can appoint a super administrator.

**Super administrators** — Grant and revoke ordinary administrator privileges. Super administrators also have the permissions of ordinary administrators.

**Administrators** — Manage guests and supported transfers, review all device logs and access protected items without a password. Ordinary administrators cannot appoint others. Their grants expire after an offline timeout or host restart.

**Guests** — Browse and transfer authorized content. Guests see their own tasks and upload logs, without control over other devices.

**Folder permissions** — Each root can allow uploads, deletions, both or neither. Moving and renaming require both. The global read-only setting takes priority.

**Protect individual items** — In Access Settings, add allowed users or assign a password. A list alone excludes other guests. With both options enabled, listed users skip the password and others may enter it. Parent rules still apply.

**Passwords and offline users** — Ordinary subfolders inherit the current authorization. Refreshing or opening a separately protected item can require another prompt. Authorized managers can revoke roles from the offline list.

**Disconnect or block** — Removal disconnects the IP and its transfers for about five seconds. A block persists until removed. Check whether other devices share that IP first.

</details>

<details open>
<summary><strong>Devices and activity</strong></summary>

**Online members** — The header shows online users. An avatar ring indicates an upload. Hosts and authorized administrators can open the visitor list from the member menu.

**Other devices** — Open Transfer Center and select Other Devices to inspect the current item, path, speed and time remaining. Authorized managers can pause, resume or cancel supported tasks.

**Device logs** — Review host time, device, path and result for transfers, folder creation, copies, renames, moves, deletions and some permission changes or undo operations. External file manager actions may be absent.

</details>

<details open>
<summary><strong>Mount a shared drive</strong></summary>

**Connect to a host** — Refresh the LAN list or enter the host IP and port. Confirm that sharing is enabled, then choose Connect and Mount where available.

**Mount and disconnect** — Select Mount on the device card. Open the drive in This PC on Windows or Finder on Mac. When finished, unmount it in the app or eject the volume in Finder.

**Browser visitors** — Choose Mount as Drive and follow the system instructions. Windows needs WebClient. On Mac, enter the WebDAV address in Finder under Go → Connect to Server. Confirm locally and disconnect manual mappings on that device.

</details>

<details open>
<summary><strong>Network and appearance</strong></summary>

**HTTP and HTTPS** — Copy a fresh address after switching protocols. For a self-signed HTTPS certificate, verify the host address and fingerprint with its owner. HTTP sends passwords and content in plain text.

**Discovery issues** — Check that both devices can communicate and that guest isolation is off. Test the full address. Review local network access on Mac and private network firewall permissions on Windows.

**Themes and backgrounds** — Choose light, dark, system or custom colors. The host can configure a background, blur and panel opacity. Desktop browsers also offer pointer effects.

**Mobile layout** — Long-press an item for its menu. The sidebar, file views, player and transfers adapt to the screen. Hover previews and drive mapping depend on your device.

</details>

## Working together

<details open>
<summary><strong>Everyday workflows</strong></summary>

**Review footage** — Share a read-only folder. Send a QR code to reviewers so they can preview clips on their phones. Test access as a guest first.

**Collect photos** — Create a separate writable folder and share its link with contributors. Verify file counts and sizes before deleting originals.

**Hand off a project** — Collect external assets in your editing software first. Send the project folder in private chat. Open the saved project on the other computer and check media references.

**One-time or ongoing access** — For one delivery, send a copy or a temporary link. For frequent visits, use a favorite or a mounted drive while the host is online.

**Prevent accidental deletion** — Keep original footage read-only. Give contributors upload access to a separate folder and reserve deletion rights for maintainers.

</details>

<details open>
<summary><strong>How transfers work</strong></summary>

**Shared folders** — Downloads read files from the host. Uploads write directly to the selected host folder. Changes may affect everyone using that location.

**Why wait for acceptance?** — Online private transfers begin after the recipient accepts. The host forwards chunks as they arrive. Keep all participants connected until the receiving device confirms completion.

**When can I disconnect?** — For an offline delivery, wait for staging to finish before disconnecting the sender. Keep the host running until the recipient has saved the file.

**Speed and time remaining** — Estimates change with network throughput and disk speed. A slow destination can reduce the sender’s reported speed.

**Cancel, remove or recall** — Cancel stops an active transfer. Remove clears its record. Recall changes the message in chat. Check the destination separately for files already written.

</details>

## Troubleshooting

<details open>
<summary><strong>The startup screen keeps waiting</strong></summary>

Confirm that the other computer has enabled sharing. Refresh the device list and try its full link. Check the current IP, protocol and port after network changes.

</details>

<details open>
<summary><strong>The website works but mounting fails</strong></summary>

Check WebDAV access separately. Verify the certificate, account and address. On Windows check WebClient. On Mac test the address in Finder.

</details>

<details open>
<summary><strong>Certificate warning or blocked in-app browser</strong></summary>

Ask the host to verify the address and certificate fingerprint. Try a system browser after verification. Stop if you cannot confirm the host.

</details>

<details open>
<summary><strong>Browsing works but edits fail</strong></summary>

Check the global write setting and permissions on both folders. Renaming and moving require upload and deletion rights.

</details>

<details open>
<summary><strong>Folder refused or “Name is not allowed”</strong></summary>

Choose an ordinary writable subfolder. Some browsers reject protected paths or filenames. Use the desktop client for missing items and compare file counts.

</details>

<details open>
<summary><strong>Two online users cannot find each other</strong></summary>

Make sure both joined the same host. Reopen the contact list and select the recipient. For missing alerts, check the pop-up setting and click the page once.

</details>

<details open>
<summary><strong>Video has sound but no picture</strong></summary>

Press Play first. Check the codec in Media Properties. Try compatibility mode or download the original. The Mac client does not bundle FFmpeg.

</details>

<details open>
<summary><strong>Report a problem</strong></summary>

Include both systems, versions, file size, steps and error text. Remove IP addresses, names, private paths, access codes and personal messages before posting.

</details>

## Build and contribute

<details open>
<summary><strong>Build the desktop clients from source</strong></summary>

Get the dual-platform source package from [Releases](https://github.com/didi85101/XunDrop/releases). The Windows service lives in `win/App.cs`. The Mac project uses `mac/App.cs`, `mac/Mac.cs` and `mac/Launcher.swift`. Both platforms have a `browser.html` interface.

**Windows x64** — Prepare .NET Framework 4.8 and WebView2, then run the following in PowerShell from the extracted directory.

```powershell
Set-Location .\win
.\build.cmd
```

Keep LICENSE.txt and NOTICE.txt with the Windows executable.

**Apple Silicon** — Build the Windows receiver first as described in the source package. Install Xcode Command Line Tools and the arm64 .NET 10 SDK. Point SDK at the directory containing dotnet, host and shared.

```bash
cd mac
SDK=/absolute/path/to/dotnet-sdk bash package.sh
```

The resulting app bundles its runtime. The local build uses an ad hoc signature and has not been notarized by Apple.

</details>

[Report a problem](https://github.com/didi85101/XunDrop/issues) with the operating system and app version on both devices, the steps you took and any error message. Redact private details first.

---

<p align="center"><img src="docs/avatar1.png" width="50" alt="zhang" />　 <img src="docs/avatar2.png" width="50" alt="Suyiyu" /><br /><strong>zhang　·　Suyiyu</strong><br /><sub>XunDrop core developers</sub></p>

<p align="center"><a href="https://github.com/didi85101/XunDrop/releases">Release history</a>　 · 　<a href="#quick-start">Back to quick start ↑</a></p>
