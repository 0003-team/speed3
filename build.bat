@echo off
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe

echo Compiling speedthree from src/...
"%CSC%" /target:winexe /optimize+ /win32icon:"logo.ico" /win32manifest:"app.manifest" /out:"speedthree.exe" /recurse:"src\*.cs" /r:System.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Data.dll

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ========================================
    echo Build Successful: speedthree.exe
    echo ========================================
) else (
    echo.
    echo [ERROR] Compilation failed.
)
