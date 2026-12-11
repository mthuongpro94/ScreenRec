@echo off
rem Bien dich bang csc.exe co san cua Windows (.NET Framework 4.x), khong can Visual Studio
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe

"%CSC%" /nologo /target:winexe /win32icon:ScreenRec.ico /platform:anycpu /codepage:65001 /optimize+ /out:ScreenRec.exe ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Program.cs

if exist ScreenRec.exe (echo Xong: ScreenRec.exe) else (echo Loi bien dich)
pause
