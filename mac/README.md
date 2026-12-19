# 熙俊快传 XunDrop 3.0.2 Pro · macOS 

适用于 Apple Silicon，目标 macOS 14 或以上。基于用户提供的 Windows 版 App.cs、browser.html 和附带资源移植，保留原有 C# 服务及网页控制台。桌面窗口使用 Swift、AppKit 和 WKWebView。应用内置 arm64 .NET 运行时，使用时不需要安装 SDK。

## 使用

双击 XunDrop.app。允许本地网络权限后，在可信局域网中选择「共享本机文件夹」或「连接另一台设备的共享」。建议先使用空的专用目录。首次选择共享目录即启动共享，默认无密码且允许写入和删除。可先通过菜单「文件 → 主机控制台」设置密码，关闭「允许写入和上传」。在主机控制台复制对外链接给同一局域网内的设备。默认使用本机生成的自签名 HTTPS 证书，其他设备可能提示证书未受信任，请核对地址及设备身份。本程序不安装系统根证书。

点击红色关闭按钮会收起主窗口并继续运行。点菜单栏双向箭头或程序坞图标可恢复窗口。使用 ⌘Q 或菜单栏「退出并停止共享」才会退出服务。下次启动保留目录配置，需手动重新开启共享。配置位于 ~/Library/Application Support/XunDrop，沿用原程序的密码存储方式，勿复用重要密码或共享此配置目录。

## 构建

使用 Apple Silicon Mac、Xcode Command Line Tools、arm64 .NET 10 SDK。此次用 10.0.405 编译，内置运行时 10.0.16。在本目录运行以下命令，将路径换成包含 dotnet、host、shared 的 SDK 根目录，建议使用单独解压的 SDK。

    SDK=/absolute/path/to/dotnet-sdk bash package.sh

生成本地临时签名的 XunDrop.app，无 Apple 公证。请先在 Windows 构建 win 目录中的 3.0.2 Pro 接收端，再打包 Mac 应用。Mac 使用 NetFS 挂载和系统登录项。远程共享使用应用内浏览。媒体转码未附带 FFmpeg，支持从 /opt/homebrew/bin 查找 ffmpeg 和 ffprobe。原格式播放取决于 WebKit 的编解码支持。
