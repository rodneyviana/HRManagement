metadata description = 'Deploys the HRManagement Razor Pages app to Azure App Service with Azure SQL Database.'

targetScope = 'subscription'

@description('Name of the environment. Used for resource naming and the azd-env-name tag.')
@minLength(1)
@maxLength(24)
param environmentName string

@description('Azure region for all resources.')
@minLength(1)
param location string

@description('Name of the resource group. Defaults to rg-<environmentName>.')
param resourceGroupName string = ''

@description('Short prefix used when naming resources.')
@minLength(3)
@maxLength(11)
param namePrefix string = 'hrmgmt'

@description('App Service plan SKU. B1 is the cost-conscious training default.')
@allowed([
  'F1'
  'B1'
  'S1'
  'P0v3'
])
param appServicePlanSku string = 'B1'

@description('Azure SQL database SKU. Basic is the cost-conscious training default.')
@allowed([
  'Basic'
  'S0'
  'GP_S_Gen5_1'
])
param sqlDatabaseSku string = 'Basic'

@description('Object ID of the Microsoft Entra principal to set as SQL administrator. azd supplies this automatically.')
param principalId string = ''

@description('Display name or UPN of the Microsoft Entra SQL administrator.')
param principalName string = ''

@description('Type of the Microsoft Entra SQL administrator principal.')
@allowed([
  'User'
  'Group'
  'Application'
])
param principalType string = 'User'

@description('Disable SQL authentication entirely and require Microsoft Entra authentication.')
param useEntraOnlyAuth bool = true

@description('Optional SQL authentication administrator login. Leave empty when using Entra-only authentication.')
param sqlAdminLogin string = ''

@description('Optional SQL authentication administrator password. Supply via environment variable, never in a parameter file.')
@secure()
param sqlAdminPassword string = ''

@description('Create the firewall rule that allows connections from Azure services, including App Service.')
param allowAzureServices bool = true

@description('Optional client IP address allowed through the SQL firewall so migrations can be run locally.')
param clientIpAddress string = ''

@description('Allow DatabaseInitializer to run EF Core migrations at application startup. Keep false for least privilege.')
param runMigrationsAtStartup bool = false

@description('Retention, in days, for the Log Analytics workspace and diagnostic settings.')
@minValue(30)
@maxValue(730)
param logRetentionInDays int = 30

@description('Additional tags applied to every resource.')
param tags object = {}

var abbrs = loadJsonContent('abbreviations.json')
var resourceToken = toLower(uniqueString(subscription().id, environmentName, namePrefix))
var rgName = empty(resourceGroupName) ? '${abbrs.resourceGroup}-${environmentName}' : resourceGroupName

var defaultTags = {
  workload: 'hrmanagement'
  environment: environmentName
  costCenter: 'training'
  'azd-env-name': environmentName
}
var allTags = union(defaultTags, tags)

resource resourceGroup 'Microsoft.Resources/resourceGroups@2021-04-01' = {
  name: rgName
  location: location
  tags: allTags
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  scope: resourceGroup
  params: {
    location: location
    tags: allTags
    logAnalyticsWorkspaceName: '${abbrs.logAnalyticsWorkspace}-${namePrefix}-${resourceToken}'
    applicationInsightsName: '${abbrs.applicationInsights}-${namePrefix}-${resourceToken}'
    logRetentionInDays: logRetentionInDays
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  scope: resourceGroup
  params: {
    location: location
    tags: allTags
    sqlServerName: '${abbrs.sqlServer}-${namePrefix}-${resourceToken}'
    sqlDatabaseName: 'HRManagement'
    sqlDatabaseSku: sqlDatabaseSku
    entraAdminObjectId: principalId
    entraAdminName: principalName
    entraAdminPrincipalType: principalType
    useEntraOnlyAuth: useEntraOnlyAuth
    sqlAdminLogin: sqlAdminLogin
    sqlAdminPassword: sqlAdminPassword
    allowAzureServices: allowAzureServices
    clientIpAddress: clientIpAddress
    logAnalyticsWorkspaceId: monitoring.outputs.logAnalyticsWorkspaceId
  }
}

module appService 'modules/appservice.bicep' = {
  name: 'appService'
  scope: resourceGroup
  params: {
    location: location
    tags: union(allTags, { 'azd-service-name': 'web' })
    appServicePlanName: '${abbrs.appServicePlan}-${namePrefix}-${resourceToken}'
    webAppName: '${abbrs.webApp}-${namePrefix}-${resourceToken}'
    appServicePlanSku: appServicePlanSku
    sqlServerFqdn: sql.outputs.sqlServerFqdn
    sqlDatabaseName: sql.outputs.sqlDatabaseName
    sqlAdminLogin: sqlAdminLogin
    sqlAdminPassword: sqlAdminPassword
    runMigrationsAtStartup: runMigrationsAtStartup
    applicationInsightsConnectionString: monitoring.outputs.applicationInsightsConnectionString
    logAnalyticsWorkspaceId: monitoring.outputs.logAnalyticsWorkspaceId
  }
}

// No secrets are emitted below: no passwords, no instrumentation keys, no publishing profiles.
output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = subscription().tenantId
output AZURE_RESOURCE_GROUP string = resourceGroup.name

output SERVICE_WEB_NAME string = appService.outputs.webAppName
output SERVICE_WEB_URI string = appService.outputs.webAppUrl
output SERVICE_WEB_PRINCIPAL_ID string = appService.outputs.webAppPrincipalId

output AZURE_SQL_SERVER_NAME string = sql.outputs.sqlServerName
output AZURE_SQL_SERVER_FQDN string = sql.outputs.sqlServerFqdn
output AZURE_SQL_DATABASE_NAME string = sql.outputs.sqlDatabaseName

@description('Passwordless connection string for local tooling such as dotnet ef. Contains no credential.')
output AZURE_SQL_CONNECTION_STRING_FOR_TOOLS string = 'Server=tcp:${sql.outputs.sqlServerFqdn},1433;Initial Catalog=${sql.outputs.sqlDatabaseName};Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;Authentication="Active Directory Default";'

output APPLICATIONINSIGHTS_NAME string = monitoring.outputs.applicationInsightsName
output AZURE_LOG_ANALYTICS_WORKSPACE_NAME string = monitoring.outputs.logAnalyticsWorkspaceName
