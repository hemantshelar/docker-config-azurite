# Workaround for "Expected 1 .csproj but found 2" - func picks up WorkerExtensions.csproj in obj/
# Remove obj (and optionally bin) so only the main .csproj is found, then start
$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projDir = Split-Path -Parent $scriptDir

Push-Location $projDir
try {
    if (Test-Path obj) { Remove-Item -Recurse -Force obj }
    func start
} finally {
    Pop-Location
}
