@echo off
rem Builds StayAwake.exe with the C# compiler that ships with Windows. Nothing to install.
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:stayawake.ico /out:StayAwake.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll Session.cs StayAwake.cs
pause
