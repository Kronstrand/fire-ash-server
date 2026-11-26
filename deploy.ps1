$ErrorActionPreference = "Stop"

$ProjectDir = $PSScriptRoot
$PublishDir = Join-Path $ProjectDir "publish"
$Executable = Join-Path $PublishDir "fire-ash-server"

$Pi = "moonstone@moonzone.local"
$RemotePath = "/home/moonstone/server/fire-ash-server"

Write-Host "=== Publishing Fire & Ashes ==="

dotnet publish $ProjectDir `
    -c Release `
    -r linux-arm64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -o $PublishDir

if (-not (Test-Path $Executable)) {
    throw "Published executable not found: $Executable"
}

Write-Host "=== Checking connected players ==="

$connections = ssh $Pi "ss -tn state established '( sport = :4123 )' | tail -n +2"

if ($connections) {
    Write-Host ""
    Write-Host "!!! WARNING: There are active connections to Fire & Ashes !!!" -ForegroundColor Yellow
    Write-Host $connections
    Write-Host ""

    Read-Host "Press Enter to continue deployment, or Ctrl+C to cancel"
}
else {
    Write-Host "No active connections found."
}

Write-Host "=== Stopping server ==="

ssh $Pi "sudo systemctl stop fire-ash"

if ($LASTEXITCODE -ne 0) {
    throw "Failed to stop Fire & Ashes."
}

Write-Host "=== Uploading server ==="

scp $Executable "${Pi}:${RemotePath}"

if ($LASTEXITCODE -ne 0) {
    Write-Host "Upload failed! Starting the existing server again..."
    ssh $Pi "sudo systemctl start fire-ash"
    throw "Failed to upload the new server."
}

Write-Host "=== Starting server ==="

ssh $Pi "sudo systemctl start fire-ash"

if ($LASTEXITCODE -ne 0) {
    throw "Failed to start Fire & Ashes."
}

Write-Host "=== Server status ==="

ssh $Pi "sudo systemctl status fire-ash"

Write-Host ""
Write-Host "=== Deployment complete! ==="