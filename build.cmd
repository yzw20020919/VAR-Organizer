@echo off
setlocal
pushd "%~dp0"
set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" (
 echo Install Microsoft .NET Framework 4.8 or 4.8.1 before building.
 popd
 exit /b 1
)
if not exist dist mkdir dist
"%compiler%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:dist\VAR-Organizer.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs
set "result=%errorlevel%"
popd
exit /b %result%
