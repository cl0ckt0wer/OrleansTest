# run_gui_test.ps1
Write-Host "Setting up GUI Test Environment..." -ForegroundColor Cyan

# 1. Start V2 API on Port 5001 (Simulating Upgrade Complete taking over the primary port, or just re-using it)
Write-Host "Starting API V2 on Port 5001..." -ForegroundColor Green
$v2 = Start-Process -FilePath "v2_verified\OrleansRollingUpgrade.Api.exe" -ArgumentList '--urls "http://localhost:5001" --SiloPort 11111 --GatewayPort 30000' -PassThru -RedirectStandardOutput "gui_api.log"

# 2. Start Blazor App
Write-Host "Starting Blazor App..." -ForegroundColor Yellow
# We use dotnet run which will host the WASM file
$gui = Start-Process -FilePath "dotnet" -ArgumentList "run --project OrleansRollingUpgrade.Blazor" -PassThru
# Note: This will block the console if not careful, but Start-Process spawns it. 
# We don't know the port easily, it is usually in launchSettings.json.

Write-Host "Processes started. Press any key to stop."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

Stop-Process -Id $v2.Id
Stop-Process -Id $gui.Id
