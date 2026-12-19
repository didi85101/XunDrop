#!/bin/bash
set -eu
cd "$(dirname "$0")"
SDK=${SDK:-$(dirname "$(command -v dotnet)")}
APP=${APP:-"$PWD/XunDrop.app"}
D="$APP/Contents"
S="$D/Resources/Service"
mkdir -p "$D/MacOS" "$S/shared"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
"$SDK/dotnet" build -c Release -p:UseSharedCompilation=false
cp bin/Release/net10.0/XunDropService.{dll,deps.json,runtimeconfig.json} "$S/"
cp "$SDK"/{dotnet,LICENSE.txt,ThirdPartyNotices.txt} "$S/"
cp -R "$SDK/host" "$S/"
cp -R "$SDK/shared/Microsoft.NETCore.App" "$S/shared/"
if [ -f ../win/XunDrop-3.0.2-Pro.exe ];then cp ../win/XunDrop-3.0.2-Pro.exe "$S/";fi
cp Info.plist "$D/"
cp XunDrop.icns "$D/Resources/"
if [ -n "${EXE:-}" ];then cp "$EXE" "$D/MacOS/XunDrop";else swiftc -target arm64-apple-macos14 Launcher.swift -o "$D/MacOS/XunDrop";fi
codesign -fs - "$APP"
codesign --verify --strict --deep "$APP"
