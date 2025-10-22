# EV Charging Server - IIS Deployment Script
# Run this script from the project directory

param(
    [string]$PublishPath = ".\publish",
    [string]$AppPoolName = "EVChargingAppPool",
    [string]$Environment = "Development"
)

Write-Host "======================================" -ForegroundColor Cyan
Write-Host "EV Charging Server - IIS Deployment" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Clean previous publish
Write-Host "[1/5] Cleaning previous publish..." -ForegroundColor Yellow
if (Test-Path $PublishPath) {
    Remove-Item -Path $PublishPath -Recurse -Force
    Write-Host "✓ Cleaned old publish folder" -ForegroundColor Green
}

# Step 2: Publish application
Write-Host ""
Write-Host "[2/5] Publishing application..." -ForegroundColor Yellow
dotnet publish -c Release -o $PublishPath

if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ Application published successfully" -ForegroundColor Green
} else {
    Write-Host "✗ Publish failed!" -ForegroundColor Red
    exit 1
}

# Step 3: Create logs folder
Write-Host ""
Write-Host "[3/5] Creating logs folder..." -ForegroundColor Yellow
$logsPath = Join-Path $PublishPath "logs"
New-Item -Path $logsPath -ItemType Directory -Force | Out-Null
Write-Host "✓ Logs folder created: $logsPath" -ForegroundColor Green

# Step 4: Update web.config
Write-Host ""
Write-Host "[4/5] Configuring web.config..." -ForegroundColor Yellow
$webConfigPath = Join-Path $PublishPath "web.config"

if (Test-Path $webConfigPath) {
    $webConfig = Get-Content $webConfigPath -Raw
    
    # Check if environment variable already exists
    if ($webConfig -match '<environmentVariables>') {
        Write-Host "✓ web.config already has environment variables section" -ForegroundColor Green
        
        # Update or add ASPNETCORE_ENVIRONMENT
        if ($webConfig -match 'name="ASPNETCORE_ENVIRONMENT"') {
            $webConfig = $webConfig -replace 'name="ASPNETCORE_ENVIRONMENT"\s+value="[^"]*"', "name=`"ASPNETCORE_ENVIRONMENT`" value=`"$Environment`""
            Write-Host "✓ Updated ASPNETCORE_ENVIRONMENT to: $Environment" -ForegroundColor Green
        } else {
            $webConfig = $webConfig -replace '</environmentVariables>', "  <environmentVariable name=`"ASPNETCORE_ENVIRONMENT`" value=`"$Environment`" />`r`n    </environmentVariables>"
            Write-Host "✓ Added ASPNETCORE_ENVIRONMENT: $Environment" -ForegroundColor Green
        }
        
        $webConfig | Set-Content $webConfigPath -NoNewline
    } else {
        # Add environment variables section
        $envVarSection = @"
    <environmentVariables>
      <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="$Environment" />
    </environmentVariables>
"@
        $webConfig = $webConfig -replace '(</aspNetCore>)', "$envVarSection`r`n  `$1"
        $webConfig | Set-Content $webConfigPath -NoNewline
        Write-Host "✓ Added environment variables section to web.config" -ForegroundColor Green
    }
} else {
    Write-Host "⚠ web.config not found - it will be created by IIS" -ForegroundColor Yellow
}

# Step 5: Set permissions
Write-Host ""
Write-Host "[5/5] Setting permissions..." -ForegroundColor Yellow
try {
    icacls $PublishPath /grant "IIS_IUSRS:(OI)(CI)R" /T | Out-Null
    icacls $logsPath /grant "IIS_IUSRS:(OI)(CI)M" /T | Out-Null
    Write-Host "✓ Permissions set for IIS_IUSRS" -ForegroundColor Green
} catch {
    Write-Host "⚠ Could not set permissions automatically" -ForegroundColor Yellow
    Write-Host "  Please run manually: icacls `"$PublishPath`" /grant `"IIS_IUSRS:(OI)(CI)R`" /T" -ForegroundColor Yellow
}

# Summary
Write-Host ""
Write-Host "======================================" -ForegroundColor Cyan
Write-Host "Deployment Summary" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan
Write-Host "Publish Path:    $PublishPath" -ForegroundColor White
Write-Host "Environment:     $Environment" -ForegroundColor White
Write-Host "Logs Path:       $logsPath" -ForegroundColor White
Write-Host ""

Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "1. Ensure MongoDB is running:" -ForegroundColor White
Write-Host "   Get-Service MongoDB" -ForegroundColor Gray
Write-Host ""
Write-Host "2. Copy published files to IIS server (if deploying remotely)" -ForegroundColor White
Write-Host ""
Write-Host "3. In IIS Manager:" -ForegroundColor White
Write-Host "   - Create/Update Application Pool: $AppPoolName" -ForegroundColor Gray
Write-Host "   - Point website to: $PublishPath" -ForegroundColor Gray
Write-Host "   - Restart application pool" -ForegroundColor Gray
Write-Host ""
Write-Host "4. Access Swagger at: http://your-server/swagger" -ForegroundColor White
Write-Host ""

# Optionally restart app pool if it exists
$poolExists = Get-WebAppPoolState -Name $AppPoolName -ErrorAction SilentlyContinue
if ($poolExists) {
    Write-Host "Found existing application pool: $AppPoolName" -ForegroundColor Cyan
    $restart = Read-Host "Restart application pool now? (Y/N)"
    if ($restart -eq 'Y' -or $restart -eq 'y') {
        Restart-WebAppPool -Name $AppPoolName
        Write-Host "✓ Application pool restarted" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "✓ Deployment preparation complete!" -ForegroundColor Green
Write-Host ""
