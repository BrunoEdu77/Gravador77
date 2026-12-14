@echo off
setlocal
cd /d "%~dp0"
if exist "ffmpeg\bin\ffmpeg.exe" goto ready
powershell -NoProfile -Command "$ErrorActionPreference='Stop'; $root=(Get-Location).Path; $zip=Join-Path $root 'ffmpeg-download.zip'; $tmp=Join-Path $root 'ffmpeg-extract'; $env:TEMP=$root; $env:TMP=$root; Invoke-WebRequest -UseBasicParsing 'https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip' -OutFile $zip; Expand-Archive -LiteralPath $zip -DestinationPath $tmp -Force; $src=Get-ChildItem -LiteralPath $tmp -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'bin\ffmpeg.exe') } | Select-Object -First 1; if (-not $src) { throw 'FFmpeg nao encontrado no ZIP' }; New-Item -ItemType Directory -Path (Join-Path $root 'ffmpeg') -Force | Out-Null; Copy-Item -LiteralPath (Join-Path $src.FullName 'bin') -Destination (Join-Path $root 'ffmpeg') -Recurse -Force; Remove-Item -LiteralPath $tmp -Recurse -Force; Remove-Item -LiteralPath $zip -Force"
if errorlevel 1 goto fail
:ready
set "FFBIN=%~dp0ffmpeg\bin"
"%FFBIN%\ffmpeg.exe" -version
if errorlevel 1 goto fail
powershell -NoProfile -Command "$p=[string][Environment]::GetEnvironmentVariable('Path','User'); $b=$env:FFBIN; if (($p -split ';') -notcontains $b) { [Environment]::SetEnvironmentVariable('Path', (($p.TrimEnd(';')+';'+$b).TrimStart(';')), 'User') }"
if errorlevel 1 goto fail
echo FFmpeg pronto. Feche e reabra o Gravador77. Se necessario, saia e entre no Windows para atualizar o PATH.
pause
exit /b 0
:fail
echo Falha ao preparar FFmpeg.
pause
exit /b 1
