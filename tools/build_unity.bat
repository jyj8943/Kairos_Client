@echo off
setlocal EnableExtensions
rem ===================================================================
rem  LAUNCH:ER Day 8 - One-click Unity build (Windows / Win64) + zip
rem  Usage   : build_unity.bat 0.1.1
rem            or double-click and type the version when asked.
rem  Output  : %OUT_ROOT%\Kairos_v<version>_<yyyyMMdd>\Kairos.exe ...
rem            %OUT_ROOT%\Kairos_v<version>_<yyyyMMdd>.log
rem            %OUT_ROOT%\Kairos_v<version>_<yyyyMMdd>.zip
rem  CLOSE the Unity Editor for this project first, or the build fails.
rem  Scenes  : the scene list in Build Profiles (Build Settings).
rem  Exit    : 0 = success, 1 = failure.
rem  README  : tools\README_template.txt is copied next to Kairos.exe as
rem            README.txt with {VERSION} filled in (UTF-8 with BOM, CRLF).
rem  Version : the given version must equal Player Settings > Version
rem            (bundleVersion in ProjectSettings.asset). If not, stop
rem            before building. This script never changes the game
rem            version: set it in Unity yourself, then build again.
rem  CI      : when CI is defined (GitHub Actions sets CI=true), no pause.
rem  Comments are in English on purpose: Korean text in .bat files
rem  can break depending on the file encoding / console code page.
rem ===================================================================

rem ---- 1) Paths: keep the value if already defined, else use default --
rem      Replace 6000.3.24f1 with your editor version folder in Unity Hub.
if not defined UNITY    set "UNITY=C:\Unity\6000.3.24f1\Editor\Unity.exe"
rem      PROJECT defaults to the parent folder of this .bat (repo root).
if not defined PROJECT  for %%I in ("%~dp0..") do set "PROJECT=%%~fI"
if not defined OUT_ROOT set "OUT_ROOT=D:\Launcher\Builds"
rem -------------------------------------------------------------------

set "GAME=Kairos"
set "RC=1"
if "%PROJECT:~-1%"=="\" set "PROJECT=%PROJECT:~0,-1%"
if "%OUT_ROOT:~-1%"=="\" set "OUT_ROOT=%OUT_ROOT:~0,-1%"

rem ---- 2) Version: first argument, or ask --------------------------
set "VERSION=%~1"
if not defined VERSION set /p "VERSION=Build version (e.g. 0.1.1): "
if not defined VERSION goto :err_version

rem ---- 3) Date (locale-independent, so %date% is not used) ---------
set "TODAY="
for /f "usebackq delims=" %%D in (`powershell -NoProfile -Command "Get-Date -Format yyyyMMdd"`) do set "TODAY=%%D"
if not defined TODAY goto :err_date

set "NAME=%GAME%_v%VERSION%_%TODAY%"
set "OUT=%OUT_ROOT%\%NAME%"
set "LOG=%OUT_ROOT%\%NAME%.log"
set "ZIP=%OUT_ROOT%\%NAME%.zip"
set "README_SRC=%~dp0README_template.txt"
set "README_OUT=%OUT%\README.txt"

rem ---- 4) Checks and output folder ---------------------------------
if not exist "%PROJECT%\Assets" goto :err_project

rem      Player Settings version (bundleVersion) must match VERSION.
set "PS_FILE=%PROJECT%\ProjectSettings\ProjectSettings.asset"
if not exist "%PS_FILE%" goto :err_ps_version
set "PS_VERSION="
for /f "tokens=1,* delims=: " %%A in ('findstr /r /c:"^ *bundleVersion:" "%PS_FILE%"') do set "PS_VERSION=%%B"
if not defined PS_VERSION goto :err_ps_version
if not "%PS_VERSION%"=="%VERSION%" goto :err_version_mismatch
echo [OK] Version %VERSION% matches Player Settings.

if not exist "%README_SRC%" goto :err_readme_missing

if not exist "%UNITY%" goto :err_engine
if exist "%OUT%" goto :err_exists
if exist "%ZIP%" goto :err_exists
if not exist "%OUT_ROOT%" mkdir "%OUT_ROOT%"
mkdir "%OUT%"
if not exist "%OUT%" goto :err_out

rem ---- 5) Unity build -----------------------------------------------
echo [1/3] Building %GAME% v%VERSION% [Win64]
echo       Project: %PROJECT%
echo       Output : %OUT%
echo       Log    : %LOG%

"%UNITY%" -batchmode -quit -projectPath "%PROJECT%" ^
  -buildTarget win64 ^
  -buildWindows64Player "%OUT%\%GAME%.exe" ^
  -logFile "%LOG%"
set "BUILD_RC=%ERRORLEVEL%"
if not "%BUILD_RC%"=="0" goto :err_build
if not exist "%OUT%\%GAME%.exe" goto :err_build

rem ---- 6) README.txt next to Kairos.exe ----------------------------
rem      PowerShell reads/writes the text so the batch code page does not
rem      matter: fill {VERSION}, CRLF line endings, UTF-8 with BOM.
echo [2/3] README.txt: %README_OUT%
if not exist "%README_SRC%" goto :err_readme_missing
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference='Stop'; $t=[IO.File]::ReadAllText($env:README_SRC,[Text.Encoding]::UTF8); if(-not $t.Contains('{VERSION}')){ Write-Host 'Template has no {VERSION}.'; exit 2 }; $t=$t.Replace('{VERSION}',$env:VERSION); $t=[Text.RegularExpressions.Regex]::Replace($t,'\r?\n',[Environment]::NewLine); [IO.File]::WriteAllText($env:README_OUT,$t,(New-Object Text.UTF8Encoding $true))"
if errorlevel 1 goto :err_readme
if not exist "%README_OUT%" goto :err_readme

rem ---- 7) Zip (Windows tar, not the Git tar on PATH) ---------------
echo [3/3] Zipping: %ZIP%
"%SystemRoot%\System32\tar.exe" -a -c -f "%ZIP%" -C "%OUT_ROOT%" "%NAME%"
if errorlevel 1 goto :err_zip
if not exist "%ZIP%" goto :err_zip

echo.
echo [DONE] %GAME% v%VERSION%
echo        Folder : %OUT%
echo        Zip    : %ZIP%
echo        Log    : %LOG%
set "RC=0"
goto :finish

:err_version
echo [ERROR] No version given. Usage: build_unity.bat 0.1.1
goto :finish

:err_ps_version
echo [ERROR] Could not read bundleVersion from: %PS_FILE%
goto :finish

:err_version_mismatch
echo [ERROR] Version mismatch: input %VERSION% / Player Settings %PS_VERSION%
echo         Set Player Settings ^> Version to %VERSION% in Unity
echo         (or pass %PS_VERSION%), then build again. Nothing was built.
goto :finish

:err_date
echo [ERROR] Could not get today's date from PowerShell.
goto :finish

:err_engine
echo [ERROR] Unity.exe not found. Check UNITY: %UNITY%
goto :finish

:err_project
echo [ERROR] Not a Unity project folder. Check PROJECT: %PROJECT%
goto :finish

:err_exists
echo [ERROR] Output already exists. Nothing was deleted.
echo         Folder : %OUT%
echo         Zip    : %ZIP%
echo         Remove them yourself, or use another version number.
goto :finish

:err_out
echo [ERROR] Could not create the output folder: %OUT%
goto :finish

:err_build
echo [FAILED] Unity build failed (exit code %BUILD_RC%).
if not exist "%OUT%\%GAME%.exe" echo          %GAME%.exe was not created.
echo          Log: %LOG%
echo          Is the Unity Editor still open with this project?
if not exist "%LOG%" goto :finish
echo          First line with "error" in the log:
for /f "delims=" %%L in ('findstr /i /n /c:"error" "%LOG%"') do (
  echo          %%L
  goto :finish
)
echo          (no line with "error" found)
goto :finish

:err_readme_missing
echo [ERROR] README template not found: %README_SRC%
goto :finish

:err_readme
echo [ERROR] Could not create README.txt: %README_OUT%
echo         Template: %README_SRC%
echo         Nothing was zipped.
goto :finish

:err_zip
echo [ERROR] Could not create the zip: %ZIP%
goto :finish

:finish
if not defined CI pause
exit /b %RC%
