<div align="center">
  <h1><sub><img src="docs/logo.png" alt="" width="36" height="36" /></sub> 熙俊快传 <sub>XunDrop</sub></h1>

  <p><sub><a href="README_EN.md">🇬🇧 English</a> · <strong>🇨🇳 简体中文</strong></sub></p>

  <p><strong>🎉 感谢大家的支持！Star 与反馈会持续推动新版本。</strong></p>

  <h2>局域网快传，打开浏览器就开始。</h2>

  <h3>文件夹共享、双向传输、影音在线播放与访客权限管理，一台 Windows 主机，手机、电脑、平板免安装接入。</h3>

  <p>可在你的 Windows 笔记本、台式机上运行，同局域网内的其他电脑、手机、平板通过浏览器直接访问。</p>

  <p>
    <a href="https://github.com/didi85101/XunDrop/releases/latest">下载</a> ·
    <a href="#开始使用">快速上手</a> ·
    <a href="https://didi85101.github.io/XunDrop/">功能手册</a>
  </p>

  <p><sub>简体中文（其他语言后续补充）</sub></p>

  <p>
    <img src="https://img.shields.io/badge/build-passing-3fb950?style=flat-square&labelColor=27272a" alt="build 构建状态" />
    <img src="https://img.shields.io/github/v/release/didi85101/XunDrop?style=flat-square&labelColor=27272a&color=52525b" alt="最新版本" />
    <img src="https://img.shields.io/github/stars/didi85101/XunDrop?style=flat-square&labelColor=27272a&color=52525b" alt="GitHub Stars" />
  </p>
</div>

<p align="center">
  <img src="docs/client.png" alt="熙俊快传客户端主界面" width="100%" /><br />
  <sub>客户端工作区 · 深色主题 · 共享已开启</sub>
</p>

<p align="center">
  <a href="#下载"><img src="https://img.shields.io/badge/下载-993f61?style=for-the-badge&logo=github&logoColor=ffffff" alt="下载" height="24" /></a>
  <a href="#开始使用"><img src="https://img.shields.io/badge/快速上手-27272a?style=for-the-badge" alt="快速上手" height="24" /></a>
</p>

<a id="下载"></a>

## 下载

<table>
  <tr>
    <td width="50%" valign="top">
      🪟 <b>Windows</b><br /><br />
      V2.7.6 Pro · x64 · EXE 绿色免安装，双击即用，不写注册表。<br /><br />
      <a href="https://github.com/didi85101/XunDrop/releases/latest">⬇ 下载 Windows 版</a><br />
      <sub>XunDrop-Windows-x64-V2.7.6-Pro.exe</sub>
    </td>
    <td width="50%" valign="top">
      🍎 <b>macOS</b><br /><br />
      安装包 · 双击运行，在 Releases 中选择对应版本。<br /><br />
      <a href="https://github.com/didi85101/XunDrop/releases/latest">⬇ 下载 macOS 版</a>
    </td>
  </tr>
</table>

<a id="what-you-can-do"></a>

## 你可以做什么

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/shot1.png" alt="浏览器端全部共享页面" width="100%" /><br />
      <b>浏览器直达共享</b><br />
      访客无需安装 App，浏览器打开 HTTPS 链接、输入密码即可浏览目录、搜索筛选、下载与上传；左侧导航、收藏夹与磁盘容量一目了然。
    </td>
    <td width="50%" valign="top">
      <img src="docs/shot2.png" alt="传输中心面板" width="100%" /><br />
      <b>双向文件传输</b><br />
      文件与整文件夹可拖入上传，手机相册直传；文件夹按原层级保存、同名自动编号。传输中心显示进度、实时速度曲线与 ETA，支持暂停、继续、取消、重试。
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/shot3.png" alt="网页内音视频播放器" width="100%" /><br />
      <b>影音在线播放</b><br />
      图片、PDF、DOCX 与文本直接预览；音视频原片播放，不可播时切兼容模式（360p / 540p）。支持 0.5–2 倍速、画中画、全屏、悬停预览与 80 个位置续播记忆。
    </td>
    <td width="50%" valign="top">
      <img src="docs/shot4.png" alt="访客管理面板" width="100%" /><br />
      <b>访客与权限管理</b><br />
      主机、超级管理员、成员管理员、普通访客四级角色；目录可设只读 / 上传 / 删除，支持指定名单与独立密码，另有移出与黑名单。
    </td>
  </tr>
</table>

- **局域网自动发现** — 广播识别同网设备，3–5 秒在线检测，也可手动输入 IP 与端口；新设备接入核对证书 SHA-256 指纹。
- **跨设备挂载** — Windows 映射为本地盘符、主机网页「挂载到本地」选择盘符；访客电脑可用 WebDAV 路径或 PowerShell 映射。
- **分享与聊天** — 文件链接 / 二维码、限时 + 次数 + 提取码的临时 ZIP 分享，公开聊天与私聊文件卡片。

<a id="platforms"></a>

## 支持平台

主机运行在 Windows 上，访客设备只需要一个浏览器，无需安装 App、无需注册账号。

<details open>
<summary>🪟 <strong>Windows 主机</strong> · EXE · 绿色免安装</summary>

**稳定版 · x64**

Windows 10 / 11 x64 · 双击即用，不写注册表。

```text
下载 XunDrop-Windows-x64-V2.7.6-Pro.exe → 双击运行 → 添加目录即可共享
```

收起到系统托盘后台运行，支持开机自启、后台重连与窗口置顶。

<a href="https://github.com/didi85101/XunDrop/releases/latest">下载最新版本 →</a>
</details>

<details>
<summary>🌐 <strong>访客设备</strong> · 浏览器访问 · 无需安装</summary>

**电脑**：Edge / Chrome / Firefox / Safari 打开共享链接即可。

**手机 / 平板**：扫码或输入链接，相册照片视频可直接上传。

不安装任何 App，不注册账号，文件只在你的局域网内传输。
</details>

<details>
<summary>💽 <strong>跨设备挂载为磁盘</strong> · WebDAV</summary>

**Windows 客户端**：刷新局域网设备或手动输入对方 IP 端口，选择「连接并挂载」创建盘符；主机网页也可从根目录或文件夹菜单「挂载到本地」，自选可用盘符。

**访客电脑**：网页提供 WebDAV 路径与 PowerShell 映射命令，在本机完成映射。

**Mac / Linux / 移动设备**：网页内提供对应连接地址与第三方客户端使用指引。
</details>

<a id="get-started"></a>

## 开始使用

三步把文件夹共享给同网设备：

1. 打开熙俊快传，点击「添加目录」添加一个或多个文件夹，设置访问密码、写入开关与人数上限，确认状态为「共享已开启」。
2. 点击「自动检测 IP」，复制主机显示的完整 HTTPS 共享链接。
3. 其他设备连接同一局域网，浏览器打开链接、输入密码，即可浏览、上传、下载与播放。

<details>
<summary><strong>升级方法</strong>：等待当前传输结束、断开已挂载盘符、从托盘退出旧版，再运行新版；浏览器若仍显示旧界面按 <code>Ctrl + F5</code> 刷新。</summary>
</details>

<a id="documentation"></a>

## 文档

| 需求 | 从这里开始 |
|---|---|
| 快速上手 | [功能手册（GitHub Pages）](https://didi85101.github.io/XunDrop/) · 从共享到接收 |
| 目录整理 | 导航定位、搜索筛选排序、多选操作、撤销与回收站 |
| 文件传输 | 拖入上传、手机相册、原层级保存、传输中心暂停重试与 ETA |
| 在线预览播放 | 图片 / PDF / DOCX 预览 · 原片与兼容模式、倍速续播、快捷键 |
| 分享与聊天 | 链接二维码、临时提取码、公开聊天与私聊卡片 |
| 权限管理 | 四级角色、目录读写规则、名单与独立密码、移出黑名单 |
| 设备与日志 | 在线成员、其他设备任务管理、操作日志 |
| 跨设备挂载 | Windows 盘符映射 · WebDAV / PowerShell 指引 |
| 新设备接入 | 证书指纹核对、域名入口、主题背景与手机布局 |

<a id="team"></a>

## 团队

<table>
  <tr>
    <td align="center" width="200">
      <img src="docs/avatar1.png" width="80" height="80" style="border-radius:50%" alt="zhang 头像" /><br />
      <b>zhang</b><br />
      <sub>核心开发 · <a href="https://github.com/didi85101?tab=repositories">GitHub</a></sub>
    </td>
    <td align="center" width="200">
      <img src="docs/avatar2.png" width="80" height="80" style="border-radius:50%" alt="Suyiyu 头像" /><br />
      <b>Suyiyu</b><br />
      <sub>核心开发 · <a href="https://github.com/didi85101?tab=repositories">GitHub</a></sub>
    </td>
  </tr>
</table>
