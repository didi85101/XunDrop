@echo off
setlocal
pushd "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /unsafe /platform:x64 /optimize+ /codepage:65001 /r:System.IO.Compression.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll /r:Microsoft.CSharp.dll /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /resource:mp4box.js,mp4box.js /resource:browser.html,browser.html /resource:unlock.html,unlock.html /resource:Microsoft.Web.WebView2.Core.dll,Microsoft.Web.WebView2.Core.dll /resource:Microsoft.Web.WebView2.WinForms.dll,Microsoft.Web.WebView2.WinForms.dll /resource:WebView2Loader.dll,WebView2Loader.dll /resource:..\downloads\XunDrop-Windows-3.0.2-Pro.exe,XunDrop-Windows-3.0.2-Pro.exe /win32icon:icon.ico /out:XunDrop-3.0.2-Pro.exe App.cs
set "RC=%ERRORLEVEL%"
popd
exit /b %RC%
