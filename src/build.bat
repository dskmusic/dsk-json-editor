@echo off
rem Compila DSK JSON Editor (usa el compilador C# que ya trae Windows)
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:app.ico /win32manifest:app.manifest /resource:app.ico,app.ico /resource:..\docs\USER_GUIDE.es.md,manual.md /resource:..\docs\USER_GUIDE.en.md,manual_en.md /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /out:..\DSKJsonEditor.exe Json.cs Ui.cs I18n.cs Main.cs
