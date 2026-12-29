@echo off
rem Builds PageTurner.exe with what every 64-bit Windows 10 or 11 already has: the C# compiler of the .NET Framework. Nothing to install. Copyright (c) 2026 Denis Miroshnikov, MIT License
setlocal
cd /d "%~dp0"
set F=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set M=%WINDIR%\System32\WinMetadata
if not exist ..\out mkdir ..\out
"%F%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /main:PageTurner.Reader /out:..\out\PageTurner.exe /win32icon:icon.ico ^
 /resource:..\res\values\strings.xml,en /resource:..\res\values-ru\strings.xml,ru /resource:..\res\values-it\strings.xml,it /resource:icon.ico,icon ^
 /r:"%F%\WPF\PresentationCore.dll" /r:"%F%\WPF\PresentationFramework.dll" /r:"%F%\WPF\WindowsBase.dll" /r:"%F%\System.Xaml.dll" /r:"%F%\System.Xml.Linq.dll" ^
 /r:"%F%\System.Runtime.dll" /r:"%F%\System.Runtime.WindowsRuntime.dll" /r:"%F%\System.Runtime.InteropServices.WindowsRuntime.dll" ^
 /r:"%M%\Windows.Foundation.winmd" /r:"%M%\Windows.Data.winmd" /r:"%M%\Windows.Storage.winmd" /r:"%M%\Windows.Graphics.winmd" /r:"%M%\Windows.UI.winmd" Reader.cs BookView.cs Pages.cs
if errorlevel 1 exit /b 1
for %%A in (..\out\PageTurner.exe) do echo %%~zA %%~fA
