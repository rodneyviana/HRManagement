# Deploying HRManagement to Azure

This guide covers deploying the HRManagement Razor Pages application (.NET 9) to **Azure App Service** with **Azure SQL Database**, using the Bicep templates under `infra/`.

There are two supported paths:

- **Azure Developer CLI (`azd`)** — one command provisions, deploys, migrates, and smoke tests. Recommended.
- **Azure CLI (`az`)** — explicit, step-by-step. Useful for learning what each stage does.

---

## Table of contents

1. [What gets deployed](#1-what-gets-deployed)
2. [Prerequisites](#2-prerequisites)
3. [Install the Azure CLI](#3-install-the-azure-cli)
4. [Install the Azure Developer CLI](#4-install-the-azure-developer-cli)
5. [Authenticate](#5-authenticate)
6. [Select a subscription](#6-select-a-subscription)
7. [Validate the Bicep templates](#7-validate-the-bicep-templates)
8. [Provision with azd](#8-provision-with-azd-recommended)
9. [Provision with az](#9-provision-with-az-step-by-step)
10. [Deploy the application](#10-deploy-the-application)
11. [Database migration and permissions](#11-database-migration-and-permissions)
12. [Configuration reference](#12-configuration-reference)
13. [Verify the deployment](#13-verify-the-deployment)
14. [Logs and diagnostics](#14-logs-and-diagnostics)
15. [Clean up](#15-clean-up)
16. [Troubleshooting](#16-troubleshooting)
17. [Secret handling](#17-secret-handling)

---

## 1. What gets deployed

| Resource | Name pattern | Training default |
| --- | --- | --- |
| Resource group | `rg-<env>` | — |
| Log Analytics workspace | `log-hrmgmt-<token>` | 30-day retention, 1 GB/day cap |
| Application Insights | `appi-hrmgmt-<token>` | Workspace-based |
| App Service plan | `plan-hrmgmt-<token>` | Linux **B1** |
| Web app | `app-hrmgmt-<token>` | `DOTNETCORE|9.0`, system-assigned managed identity |
| SQL logical server | `sql-hrmgmt-<token>` | Microsoft Entra-only authentication |
| SQL database | `HRManagement` | **Basic** (2 GB, locally redundant backups) |

`<token>` is a deterministic hash of the subscription, environment name, and prefix, so names are globally unique but stable across redeployments.

The database name is fixed to `HRManagement` because it must match `HrDbContext` and the `InitialCreate` migration.

**Estimated cost** with defaults: roughly **US$18–20/month** (B1 plan ? $13, Basic database ? $5, logs ? $0–2). Run [`azd down`](#15-clean-up) when you finish to stop charges.

### Architecture decisions

- **Passwordless database access.** The web app authenticates to Azure SQL with its system-assigned managed identity via `Authentication="Active Directory Default"`. No password exists anywhere in the system by default.
- **Public endpoint plus the Azure-services firewall rule.** Appropriate for a training lab. See [Restricting network access](#restricting-network-access) for the private-endpoint upgrade path.
- **Least privilege.** The app identity receives `db_datareader` + `db_datawriter` only. Migrations are applied out-of-band by an administrator, which is why `runMigrationsAtStartup` defaults to `false`.

---

## 2. Prerequisites

| Requirement | Check with | Notes |
| --- | --- | --- |
| .NET 9 SDK | `dotnet --version` | 9.0.x |
| PowerShell 7+ | `pwsh --version` | Required by the post-provision hook |
| Azure CLI 2.60+ | `az version` | [Install](#3-install-the-azure-cli) |
| Bicep CLI | `az bicep version` | `az bicep install` |
| Azure Developer CLI 1.9+ | `azd version` | [Install](#4-install-the-azure-developer-cli) |
| `sqlcmd` | `sqlcmd -?` | Optional; the hook falls back to manual instructions |
| EF Core tools | `dotnet ef --version` | `dotnet tool install --global dotnet-ef` |

**Azure permissions:** `Contributor` on the target subscription (or on a pre-created resource group) is sufficient. The templates create **no Azure role assignments**, so `User Access Administrator` is *not* required. You also need to be able to act as the Microsoft Entra administrator of the SQL server, which the deployment sets to the identity you deploy with.

---

## 3. Install the Azure CLI

**Windows (winget):**
```powershell
winget install --exact --id Microsoft.AzureCLI
```

**Windows (MSI):** download from <https://aka.ms/installazurecliwindows>.

**macOS:**
```bash
brew update && brew install azure-cli
```

**Linux (Debian/Ubuntu):**
```bash
curl -sL https://aka.ms/InstallAzureCLIDeb | sudo bash
```

Then add the Bicep CLI and verify:
```powershell
az bicep install
az version
az bicep version
```

Upgrade later with `az upgrade` and `az bicep upgrade`.

---

## 4. Install the Azure Developer CLI

**Windows (winget):**
```powershell
winget install --exact --id Microsoft.Azd
```

**Windows (PowerShell script):**
```powershell
powershell -ex AllSigned -c "Invoke-RestMethod 'https://aka.ms/install-azd.ps1' | Invoke-Expression"
```

**macOS / Linux:**
```bash
curl -fsSL https://aka.ms/install-azd.sh | bash
```

Verify:
```powershell
azd version
```

> Restart your terminal after installing so `azd` is on `PATH`.

---

## 5. Authenticate

Sign in to both CLIs. They maintain separate credential stores.

```powershell
az login
azd auth login
```

For a device-code flow (SSH sessions, restricted browsers):
```powershell
az login --use-device-code
azd auth login --use-device-code
```

To target a specific tenant:
```powershell
az login --tenant <tenant-id>
azd auth login --tenant-id <tenant-id>
```

Confirm who you are — this identity becomes the SQL Microsoft Entra administrator:
```powershell
az account show --query "{user:user.name, tenant:tenantId}" -o table
az ad signed-in-user show --query "{id:id, upn:userPrincipalName}" -o table
```

---

## 6. Select a subscription

```powershell
az account list --query "[].{Name:name, Id:id, Default:isDefault}" -o table
az account set --subscription "<subscription-id-or-name>"
az account show --query "{name:name, id:id}" -o table
```

For `azd`, the subscription and region are stored in the environment and prompted for on first run. To set them non-interactively:
```powershell
azd env set AZURE_SUBSCRIPTION_ID <subscription-id>
azd env set AZURE_LOCATION eastus
```

Pick a region where both App Service Linux and Azure SQL are available, for example `eastus`, `eastus2`, `westeurope`, or `westus3`.

---

## 7. Validate the Bicep templates

Always validate before provisioning.

**Compile (syntax and type checking):**
```powershell
az bicep build --file infra/main.bicep --outfile $env:TEMP/main.json
az bicep build-params --file infra/main.dev.bicepparam --outfile $env:TEMP/main.params.json
```
No output means success. `infra/bicepconfig.json` promotes `secure-parameter-default`, `outputs-should-not-contain-secrets`, and `no-hardcoded-env-urls` to **errors**, so a template that leaks a secret will fail to build.

**Lint explicitly:**
```powershell
az bicep lint --file infra/main.bicep
```

**Preview changes against your subscription (what-if):**
```powershell
$env:AZURE_ENV_NAME = "hrm-dev"
$env:AZURE_LOCATION = "eastus"
$env:AZURE_PRINCIPAL_ID = (az ad signed-in-user show --query id -o tsv)
$env:AZURE_PRINCIPAL_NAME = (az ad signed-in-user show --query userPrincipalName -o tsv)

az deployment sub what-if `
  --name hrmanagement-whatif `
  --location $env:AZURE_LOCATION `
  --template-file infra/main.bicep `
  --parameters infra/main.dev.bicepparam
```

**Preview with azd:**
```powershell
azd provision --preview
```

---

## 8. Provision with azd (recommended)

```powershell
azd auth login
azd env new hrm-dev          # creates .azure/hrm-dev
azd up
```

`azd up` performs the full lifecycle:

1. Prompts for subscription and region if not already set.
2. Provisions everything in `infra/main.bicep`, passing your object ID as `principalId` so you become the SQL Entra admin.
3. Packages and deploys the `web` service (matched by the `azd-service-name: web` tag).
4. Runs the `postprovision` hook (`infra/scripts/postprovision.ps1`), which grants the managed identity least-privilege database access, applies EF Core migrations, and smoke tests the site.

Allow your workstation through the SQL firewall first so the migration step can connect:
```powershell
azd env set HRM_CLIENT_IP (Invoke-RestMethod https://api.ipify.org)
azd up
```

Useful follow-ups:
```powershell
azd provision      # infrastructure only
azd deploy         # application code only
azd env get-values # show all outputs
azd show           # resource overview and endpoint
```

Override the cost defaults for a larger lab:
```powershell
azd env set HRM_APP_SERVICE_SKU S1
azd env set HRM_SQL_SKU GP_S_Gen5_1   # serverless, auto-pauses after 60 minutes
azd provision
```

---

## 9. Provision with az (step by step)

```powershell
# 1. Identify yourself; this identity becomes the SQL Entra administrator.
$env:AZURE_ENV_NAME      = "hrm-dev"
$env:AZURE_LOCATION      = "eastus"
$env:AZURE_PRINCIPAL_ID  = (az ad signed-in-user show --query id -o tsv)
$env:AZURE_PRINCIPAL_NAME= (az ad signed-in-user show --query userPrincipalName -o tsv)
$env:HRM_CLIENT_IP       = (Invoke-RestMethod https://api.ipify.org)

# 2. Preview.
az deployment sub what-if `
  --location $env:AZURE_LOCATION `
  --template-file infra/main.bicep `
  --parameters infra/main.dev.bicepparam

# 3. Provision. The template creates the resource group itself.
az deployment sub create `
  --name hrmanagement-$(Get-Date -Format yyyyMMddHHmmss) `
  --location $env:AZURE_LOCATION `
  --template-file infra/main.bicep `
  --parameters infra/main.dev.bicepparam
```

Capture the outputs:
```powershell
$outputs = az deployment sub show --name <deployment-name> --query properties.outputs | ConvertFrom-Json
$env:AZURE_RESOURCE_GROUP    = $outputs.AZURE_RESOURCE_GROUP.value
$env:SERVICE_WEB_NAME        = $outputs.SERVICE_WEB_NAME.value
$env:SERVICE_WEB_URI         = $outputs.SERVICE_WEB_URI.value
$env:AZURE_SQL_SERVER_FQDN   = $outputs.AZURE_SQL_SERVER_FQDN.value
$env:AZURE_SQL_DATABASE_NAME = $outputs.AZURE_SQL_DATABASE_NAME.value
$outputs | Format-List
```

---

## 10. Deploy the application

**With azd:**
```powershell
azd deploy web
```

**With az** — publish, zip, and deploy:
```powershell
dotnet publish HRManagement.csproj -c Release -o ./publish
Compress-Archive -Path ./publish/* -DestinationPath ./publish.zip -Force

az webapp deploy `
  --resource-group $env:AZURE_RESOURCE_GROUP `
  --name $env:SERVICE_WEB_NAME `
  --src-path ./publish.zip `
  --type zip
```

The app setting `SCM_DO_BUILD_DURING_DEPLOYMENT=false` means Azure runs your pre-built output rather than compiling on the server, and `WEBSITE_RUN_FROM_PACKAGE=1` mounts the package read-only for faster, atomic deployments.

---

## 11. Database migration and permissions

The application's managed identity holds **`db_datareader` + `db_datawriter` only**. It cannot create or alter tables. Schema changes are applied separately by an administrator. This is why `Program.cs` reads `HRManagement:RunMigrationsAtStartup`, which the Bicep sets to `false` in Azure. Locally the flag defaults to `true`, so `dotnet run` still creates and seeds the LocalDB database exactly as before.

`azd` runs both steps automatically via the post-provision hook. To do them manually:

**Grant the managed identity access.** Connect to the **`HRManagement`** database (not `master`) as the Entra admin:
```powershell
sqlcmd -S $env:AZURE_SQL_SERVER_FQDN -d $env:AZURE_SQL_DATABASE_NAME -G -I `
  -i infra/scripts/grant-managed-identity.sql
```
Edit `infra/scripts/grant-managed-identity.sql` first and replace `<web-app-name>` with the `SERVICE_WEB_NAME` output. You can also paste the script into the Azure portal query editor.

**Apply migrations** using your own administrator identity:
```powershell
$env:ConnectionStrings__HRManagement = "Server=tcp:$($env:AZURE_SQL_SERVER_FQDN),1433;Initial Catalog=$($env:AZURE_SQL_DATABASE_NAME);Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;Authentication=`"Active Directory Default`";"

dotnet ef database update --project HRManagement.csproj

Remove-Item Env:\ConnectionStrings__HRManagement
```

Or run the whole hook yourself:
```powershell
./infra/scripts/postprovision.ps1
```

> **Trade-off.** If you prefer the app to migrate itself, set `runMigrationsAtStartup = true` and uncomment the `db_ddladmin` grant in the SQL script. That is more convenient but lets the running application alter your schema, so it is not the default.

---

## 12. Configuration reference

### Parameters (`infra/main.bicep`)

| Parameter | Default | Purpose |
| --- | --- | --- |
| `environmentName` | *required* | Naming and the `azd-env-name` tag |
| `location` | *required* | Azure region |
| `resourceGroupName` | `rg-<env>` | Resource group name |
| `namePrefix` | `hrmgmt` | Resource name prefix (3–11 chars) |
| `appServicePlanSku` | `B1` | `F1`, `B1`, `S1`, `P0v3` |
| `sqlDatabaseSku` | `Basic` | `Basic`, `S0`, `GP_S_Gen5_1` |
| `principalId` / `principalName` | `''` | Microsoft Entra SQL administrator |
| `useEntraOnlyAuth` | `true` | Disables SQL authentication entirely |
| `sqlAdminLogin` / `sqlAdminPassword` | `''` | Optional SQL-auth fallback |
| `allowAzureServices` | `true` | The `0.0.0.0` firewall rule |
| `clientIpAddress` | `''` | Optional workstation firewall rule |
| `runMigrationsAtStartup` | `false` | Startup migration guard |
| `logRetentionInDays` | `30` | Log Analytics retention |

### Application settings applied to the web app

| Setting | Value |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | From Application Insights |
| `ApplicationInsightsAgent_EXTENSION_VERSION` | `~3` (codeless instrumentation) |
| `Logging__LogLevel__Default` | `Information` |
| `Logging__LogLevel__Microsoft.AspNetCore` | `Warning` |
| `HRManagement__RunMigrationsAtStartup` | `false` |
| `WEBSITE_RUN_FROM_PACKAGE` | `1` |
| `SCM_DO_BUILD_DURING_DEPLOYMENT` | `false` |

The connection string is registered as an App Service **connection string** named `HRManagement` of type `SQLAzure`, which ASP.NET Core surfaces as the configuration key `ConnectionStrings:HRManagement` — exactly what `Program.cs` reads. No application code changes are needed.

Inspect or change settings at runtime:
```powershell
az webapp config appsettings list --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP -o table
az webapp config connection-string list --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP -o table
```

### Restricting network access

The default is a public endpoint with the `AllowAllWindowsAzureIps` rule (`0.0.0.0`–`0.0.0.0`), which permits Azure services such as App Service while keeping the server closed to the internet. To harden for production:

1. Set `publicNetworkAccess: 'Disabled'` on the SQL server.
2. Add a virtual network, a private endpoint for the SQL server, and the `privatelink.database.windows.net` private DNS zone.
3. Enable App Service regional VNet integration and set `vnetRouteAllEnabled: true`.
4. Move to an `S1` or `P0v3` plan — VNet integration is unavailable on Free and Basic tiers.

This raises cost substantially, which is why it is not the training default.

---

## 13. Verify the deployment

```powershell
# Browse the site.
Start-Process $env:SERVICE_WEB_URI

# Expect HTTP 200.
Invoke-WebRequest -Uri $env:SERVICE_WEB_URI -UseBasicParsing | Select-Object StatusCode

# Exercise a data-backed page and the API controller.
Invoke-WebRequest -Uri "$($env:SERVICE_WEB_URI)/Employees" -UseBasicParsing | Select-Object StatusCode
Invoke-RestMethod -Uri "$($env:SERVICE_WEB_URI)/api/employee"

# Confirm the managed identity exists.
az webapp identity show --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP -o json

# Confirm Entra-only authentication is enforced.
az sql server ad-only-auth get --name $env:AZURE_SQL_SERVER_NAME --resource-group $env:AZURE_RESOURCE_GROUP
```

Confirm the tables exist:
```powershell
sqlcmd -S $env:AZURE_SQL_SERVER_FQDN -d $env:AZURE_SQL_DATABASE_NAME -G -I `
  -Q "SELECT name FROM sys.tables ORDER BY name;"
```
You should see `Employees`, `TimeEntries`, and `__EFMigrationsHistory`.

---

## 14. Logs and diagnostics

**Live log stream:**
```powershell
az webapp log tail --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP
```

**Download logs:**
```powershell
az webapp log download --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP --log-file logs.zip
```

**Query Log Analytics** (`AppServiceConsoleLogs`, `AppServiceHTTPLogs`, `AppServiceAppLogs`, `AppServicePlatformLogs`, plus SQL `Errors`, `Timeouts`, `Blocks`, `Deadlocks`, `SQLInsights` are all wired up):

```powershell
$wsId = az monitor log-analytics workspace show `
  --workspace-name $env:AZURE_LOG_ANALYTICS_WORKSPACE_NAME `
  --resource-group $env:AZURE_RESOURCE_GROUP --query customerId -o tsv

az monitor log-analytics query --workspace $wsId --analytics-query @"
AppServiceConsoleLogs
| where TimeGenerated > ago(1h)
| where ResultDescription has_any ('Exception','Error','fail')
| project TimeGenerated, ResultDescription
| order by TimeGenerated desc
| take 50
"@ -o table
```

Failed requests in Application Insights:
```kusto
requests
| where timestamp > ago(1h) and success == false
| summarize count() by resultCode, name
| order by count_ desc
```

Note that logging levels come from app settings (`Logging__LogLevel__Default`), so you can raise verbosity without redeploying:
```powershell
az webapp config appsettings set --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP `
  --settings Logging__LogLevel__Default=Debug
```

---

## 15. Clean up

Deleting resources is the only way to stop charges.

**With azd:**
```powershell
azd down --purge --force
```

**With az:**
```powershell
az group delete --name $env:AZURE_RESOURCE_GROUP --yes --no-wait
```

To pause instead of delete, stop the web app (the plan still bills) and rely on the serverless database tier:
```powershell
az webapp stop --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP
```

---

## 16. Troubleshooting

**`Connection string 'HRManagement' was not found`**
The App Service connection string is missing. Verify with `az webapp config connection-string list ...`. Re-run `azd provision`.

**`Login failed for user '<token-identified principal>'`**
The managed identity has no database user. Run the grant script in [section 11](#11-database-migration-and-permissions) against the `HRManagement` database — not `master`. Then restart: `az webapp restart --name $env:SERVICE_WEB_NAME --resource-group $env:AZURE_RESOURCE_GROUP`.

**`Invalid object name 'Employees'`**
Migrations were never applied. Run `dotnet ef database update` as described in section 11.

**`CREATE TABLE permission denied` at startup**
`runMigrationsAtStartup` was set to `true` while the identity only has reader/writer roles. Either set it back to `false` and migrate out-of-band, or grant `db_ddladmin`.

**`Cannot open server ... requested by the login. Client with IP address ... is not allowed`**
Your workstation is not in the SQL firewall. Set `HRM_CLIENT_IP` and re-provision:
```powershell
azd env set HRM_CLIENT_IP (Invoke-RestMethod https://api.ipify.org)
azd provision
```

**`dotnet ef` cannot authenticate**
`Active Directory Default` uses your Azure CLI or Visual Studio sign-in. Run `az login`, confirm `az account show`, and make sure you are the SQL Entra administrator.

**Deployment fails with `SubscriptionNotAllowed` or a SKU error**
Not every SKU is available in every region. Try another region or a different `appServicePlanSku`.

**`InvalidTemplateDeployment` mentioning `administrators`**
`principalId` was empty, so no Entra admin could be set while `useEntraOnlyAuth` was `true`. Supply `AZURE_PRINCIPAL_ID` (`az ad signed-in-user show --query id -o tsv`).

**App returns HTTP 503 immediately after deployment**
Cold start on B1 can take a minute. Retry, then check `az webapp log tail`.

**`azd` picks the wrong project to deploy**
The `web` service maps to `HRManagement.csproj` at the repository root via `azure.yaml`. Ensure `dotnet publish HRManagement.csproj -c Release` succeeds locally first.

---

## 17. Secret handling

The default configuration is **fully passwordless** — there is no credential to leak.

**Guarantees built into the templates**

- `useEntraOnlyAuth = true` disables SQL authentication on the server, so no SQL login or password exists.
- The web app authenticates with its system-assigned managed identity; tokens are acquired and refreshed by `Microsoft.Data.SqlClient` with no custom code.
- `sqlAdminPassword` is marked `@secure()`, so it never appears in deployment history, logs, or portal output.
- **No deployment output contains a secret.** Passwords, instrumentation keys, and publishing profiles are deliberately excluded; `AZURE_SQL_CONNECTION_STRING_FOR_TOOLS` is passwordless and safe to share.
- `infra/bicepconfig.json` makes `outputs-should-not-contain-secrets` and `secure-parameter-default` **build errors**.
- The template creates no Azure role assignments, so deploying does not require elevated `User Access Administrator` rights.

**Parameter files contain no secrets**

`infra/main.parameters.json` uses only `${ENV_VAR}` substitution tokens. `infra/main.dev.bicepparam` uses `readEnvironmentVariable(...)` rather than literals. Both are safe to commit.

**Rules to follow**

- Never put a password in `appsettings.json`, `main.parameters.json`, or a `.bicepparam` file.
- For local development, use user secrets (the project already defines `UserSecretsId`):
  ```powershell
  dotnet user-secrets set "ConnectionStrings:HRManagement" "<connection-string>"
  ```
- If you must enable SQL authentication, pass the password only through an environment variable at deploy time, and never commit it:
  ```powershell
  $env:SQL_ADMIN_LOGIN = "sqladmin"
  $env:SQL_ADMIN_PASSWORD = (Read-Host -AsSecureString | ConvertFrom-SecureString -AsPlainText)
  ```
- Do not commit `.azure/` — it holds environment values and outputs.
- For CI/CD, use [OpenID Connect federated credentials](https://learn.microsoft.com/azure/developer/github/connect-from-azure) with `azd pipeline config` rather than storing a service principal secret.
- Rotate anything that is ever exposed, and prefer Azure Key Vault references (`@Microsoft.KeyVault(...)`) if you later add third-party API keys.
