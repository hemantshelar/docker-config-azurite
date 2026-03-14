# Upload a file to NeoEyes upload API (stores in Azurite blob)
# Usage: .\upload-sample.ps1 [path-to-file]
# Example: .\upload-sample.ps1 .\sample.jpg

param(
    [string]$FilePath = ""
)

$ApiUrl = "http://localhost:3000/upload"

if ([string]::IsNullOrEmpty($FilePath)) {
    Write-Host "Usage: .\upload-sample.ps1 C:\path\to\your\file.jpg"
    Write-Host "Example: .\upload-sample.ps1 .\sample.jpg"
    exit 1
}

if (-not (Test-Path $FilePath)) {
    Write-Host "File not found: $FilePath"
    exit 1
}

$fileName = Split-Path $FilePath -Leaf
Write-Host "Uploading $fileName to $ApiUrl ..."

try {
    $response = Invoke-RestMethod -Uri $ApiUrl -Method Post -Form @{
        file = Get-Item $FilePath
    } -Headers @{
        "X-Device-ID" = "script-test"
    }

    Write-Host "Success! Blob: $($response.blob)" -ForegroundColor Green
    Write-Host "View in Storage Explorer: Local Emulator -> Blob Containers -> neoeyes"
} catch {
    Write-Host "Error: $_" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = [System.IO.StreamReader]::new($_.Exception.Response.GetResponseStream())
        Write-Host $reader.ReadToEnd()
    }
    exit 1
}
