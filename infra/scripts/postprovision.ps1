#Requires -Version 7.0
<#
.SYNOPSIS
    Post-provision steps for the HRManagement deployment.
.DESCRIPTION
    1. Grants the App Service managed identity least-privilege access to the database.
    2. Applies EF Core migrations using the signed-in administrator identity.
    3. Runs a smoke test against the deployed site.

    Intended to be run by `azd provision` via the postprovision hook, but it can also be
    invoked manually after `az deployment sub create` by exporting the deployment outputs
    as environment variables first. See DEPLOY.md.
#>
[CmdletBinding()]
param(
    [string] $SqlServerFqdn = $env:AZURE_SQL_SERVER_FQDN,
    [string] $SqlDatabaseName = $env:AZURE_SQL_DATABASE_NAME,
    [string] $WebAppName = $env:SERVICE_WEB_NAME,
    [string] $WebAppUri = $env:SERVICE_WEB_URI,
    [switch] $SkipSmokeTest
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($SqlServerFqdn) -or
    [string]::IsNullOrWhiteSpace($SqlDatabaseName) -or
    [string]::IsNullOrWhiteSpace($WebAppName)) {
    throw 'AZURE_SQL_SERVER_FQDN, AZURE_SQL_DATABASE_NAME and SERVICE_WEB_NAME must be set. Run `azd env get-values` or see DEPLOY.md.'
}

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$adminConnectionString = "Server=tcp:$SqlServerFqdn,1433;Initial Catalog=$SqlDatabaseName;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;Authentication=`"Active Directory Default`";"

Write-Host "==> Granting least-privilege database access to '$WebAppName'" -ForegroundColor Cyan

$grantSql = @"
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$WebAppName')
    CREATE USER [$WebAppName] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [$WebAppName];
ALTER ROLE db_datawriter ADD MEMBER [$WebAppName];
"@

$sqlcmd = Get-Command sqlcmd -ErrorAction SilentlyContinue
if ($null -ne $sqlcmd) {
    # -G selects Microsoft Entra authentication; the signed-in identity must be the server's Entra admin.
    $grantSql | & sqlcmd -S $SqlServerFqdn -d $SqlDatabaseName -G -I -b
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed with exit code $LASTEXITCODE." }
}
else {
    Write-Warning 'sqlcmd was not found. Run infra/scripts/grant-managed-identity.sql manually - see DEPLOY.md.'
}

Write-Host '==> Applying EF Core migrations as the administrator identity' -ForegroundColor Cyan

$dotnetEf = & dotnet tool list --global 2>$null | Select-String -SimpleMatch 'dotnet-ef'
if ($null -eq $dotnetEf) {
    Write-Host '    Installing the dotnet-ef global tool...'
    & dotnet tool install --global dotnet-ef | Out-Host
}

Push-Location $repoRoot
try {
    $env:ConnectionStrings__HRManagement = $adminConnectionString
    & dotnet ef database update --project HRManagement.csproj | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "dotnet ef database update failed with exit code $LASTEXITCODE." }
}
finally {
    Remove-Item Env:\ConnectionStrings__HRManagement -ErrorAction SilentlyContinue
    Pop-Location
}

if (-not $SkipSmokeTest -and -not [string]::IsNullOrWhiteSpace($WebAppUri)) {
    Write-Host "==> Smoke testing $WebAppUri" -ForegroundColor Cyan
    for ($attempt = 1; $attempt -le 5; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri $WebAppUri -UseBasicParsing -TimeoutSec 60
            Write-Host "    HTTP $($response.StatusCode) received." -ForegroundColor Green
            break
        }
        catch {
            if ($attempt -eq 5) {
                Write-Warning "Smoke test did not succeed: $($_.Exception.Message)"
                Write-Warning "Inspect logs with: az webapp log tail --name $WebAppName --resource-group $env:AZURE_RESOURCE_GROUP"
            }
            else {
                Start-Sleep -Seconds 15
            }
        }
    }
}

Write-Host '==> Post-provision complete.' -ForegroundColor Green
