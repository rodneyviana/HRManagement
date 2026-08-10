// Training defaults for `az deployment sub create`.
// Contains no secrets: values are literals or read from environment variables at build time.
using 'main.bicep'

param environmentName = readEnvironmentVariable('AZURE_ENV_NAME', 'hrm-dev')
param location = readEnvironmentVariable('AZURE_LOCATION', 'eastus')
param resourceGroupName = readEnvironmentVariable('AZURE_RESOURCE_GROUP', '')

param namePrefix = 'hrmgmt'
param appServicePlanSku = 'B1'
param sqlDatabaseSku = 'Basic'
param logRetentionInDays = 30

// Microsoft Entra administrator for the SQL logical server.
// Populate with: az ad signed-in-user show --query id -o tsv
param principalId = readEnvironmentVariable('AZURE_PRINCIPAL_ID', '')
param principalName = readEnvironmentVariable('AZURE_PRINCIPAL_NAME', '')
param principalType = 'User'

// Entra-only authentication means no SQL login or password exists at all.
param useEntraOnlyAuth = true
param sqlAdminLogin = readEnvironmentVariable('SQL_ADMIN_LOGIN', '')
param sqlAdminPassword = readEnvironmentVariable('SQL_ADMIN_PASSWORD', '')

// Public endpoint plus the Azure-services firewall rule. Set HRM_CLIENT_IP to also
// allow your workstation so `dotnet ef database update` can reach the server.
param allowAzureServices = true
param clientIpAddress = readEnvironmentVariable('HRM_CLIENT_IP', '')

// Least privilege: the app identity gets db_datareader/db_datawriter only,
// and migrations are applied out-of-band by an administrator.
param runMigrationsAtStartup = false
