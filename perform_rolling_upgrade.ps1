# perform_rolling_upgrade.ps1
Write-Host "Starting Orleans Rolling Upgrade Demo..." -ForegroundColor Cyan

# 1. Start V1 (Old Version)
Write-Host "Starting API V1 on Port 5001..." -ForegroundColor Green
$v1 = Start-Process -FilePath "v1_verified\OrleansRollingUpgrade.Api.exe" -ArgumentList '--urls "http://localhost:5001" --SiloPort 11111 --GatewayPort 30000' -PassThru -RedirectStandardOutput "rolling_v1.log"

# 2. Start Harness (Load Generator)
Write-Host "Starting Test Harness..." -ForegroundColor Yellow
$harness = Start-Process -FilePath "OrleansRollingUpgrade.Harness\bin\Debug\net10.0\OrleansRollingUpgrade.Harness.exe" -PassThru -RedirectStandardOutput "harness.log"
Start-Sleep -Seconds 5

# 3. Start V2 (New Version)
Write-Host "Starting API V2 on Port 5002..." -ForegroundColor Green

$v2 = Start-Process -FilePath "v2_verified\OrleansRollingUpgrade.Api.exe" -ArgumentList '--urls "http://localhost:5002" --SiloPort 11112 --GatewayPort 30001' -PassThru -RedirectStandardOutput "rolling_v2.log"
Write-Host "V2 Started. Both versions running. Watch Harness output for mixed versions..." -ForegroundColor Cyan
Start-Sleep -Seconds 15

# 4. Stop V1
Write-Host "Stopping API V1 to complete rollout..." -ForegroundColor Red
Stop-Process -Id $v1.Id
Write-Host "V1 Stopped. Traffic should shift to 100% V2." -ForegroundColor Cyan
Start-Sleep -Seconds 15

# 5. Cleanup
Write-Host "Demo Complete. Stopping remaining processes..." -ForegroundColor Gray
Stop-Process -Id $v2.Id
Stop-Process -Id $harness.Id
Write-Host "Done."
