@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:CheckGemini /platform:x64 /resource:feed.js,engine.js /resource:offer.js,shop.js /r:System.Web.Extensions.dll /r:System.Security.dll /r:Microsoft.VisualBasic.dll /out:..\CheckGemini.exe /r:System.Net.Http.dll Gemini.cs Radar.cs Panel.cs Telegram.cs Konteks.cs Check.cs

