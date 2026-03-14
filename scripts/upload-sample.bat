@echo off
REM Upload a file to NeoEyes upload API (stores in Azurite blob)
REM Usage: upload-sample.bat [path-to-file]
REM Example: upload-sample.bat sample.jpg

set API_URL=http://localhost:3000/upload
set "FILE=%~1"

if "%FILE%"=="" (
    echo Usage: %~nx0 ^<path-to-file^>
    exit /b 1
)

if not exist "%FILE%" (
    echo File not found: %FILE%
    echo Usage: %~nx0 [path-to-file]
    exit /b 1
)

echo Uploading %FILE% to %API_URL% ...

curl -s -X POST "%API_URL%" -H "X-Device-ID: script-test" -F "file=@%FILE%"

echo.
