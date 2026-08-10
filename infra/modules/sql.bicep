metadata description = 'Azure SQL logical server, database, firewall rules and diagnostic settings.'

@description('Azure region for the SQL resources.')
param location string

@description('Tags applied to every resource.')
param tags object

@description('Name of the Azure SQL logical server.')
param sqlServerName string

@description('Name of the database. Must match the EF Core migrations in Data/Migrations.')
param sqlDatabaseName string = 'HRManagement'

@description('Service tier for the database. Basic is the cost-conscious training default.')
@allowed([
  'Basic'
  'S0'
  'GP_S_Gen5_1'
])
param sqlDatabaseSku string = 'Basic'

@description('Object ID of the Microsoft Entra principal to set as SQL administrator. Leave empty to skip.')
param entraAdminObjectId string = ''

@description('Display name or UPN of the Microsoft Entra SQL administrator.')
param entraAdminName string = ''

@description('Type of the Microsoft Entra SQL administrator principal.')
@allowed([
  'User'
  'Group'
  'Application'
])
param entraAdminPrincipalType string = 'User'

@description('Disable SQL authentication entirely and require Microsoft Entra authentication.')
param useEntraOnlyAuth bool = true

@description('Optional SQL authentication administrator login. Leave empty when using Entra-only authentication.')
param sqlAdminLogin string = ''

@description('Optional SQL authentication administrator password. Never emitted as an output.')
@secure()
param sqlAdminPassword string = ''

@description('Create the firewall rule that allows connections from Azure services, including App Service.')
param allowAzureServices bool = true

@description('Optional client IP address allowed through the SQL firewall so migrations can be run locally.')
param clientIpAddress string = ''

@description('Resource ID of the Log Analytics workspace that receives diagnostics.')
param logAnalyticsWorkspaceId string

var useSqlAuth = !empty(sqlAdminLogin)
var useEntraAdmin = !empty(entraAdminObjectId)

var skuSettings = {
  Basic: {
    sku: {
      name: 'Basic'
      tier: 'Basic'
      capacity: 5
    }
    // 2 GB is the maximum for the Basic tier.
    maxSizeBytes: 2147483648
    properties: {}
  }
  S0: {
    sku: {
      name: 'S0'
      tier: 'Standard'
      capacity: 10
    }
    maxSizeBytes: 268435456000
    properties: {}
  }
  GP_S_Gen5_1: {
    sku: {
      name: 'GP_S_Gen5_1'
      tier: 'GeneralPurpose'
      family: 'Gen5'
      capacity: 1
    }
    maxSizeBytes: 34359738368
    properties: {
      // Serverless: pause after an hour of inactivity so an idle training lab costs nothing.
      autoPauseDelay: 60
      minCapacity: json('0.5')
    }
  }
}

var selectedSku = skuSettings[sqlDatabaseSku]

var sqlAuthProperties = useSqlAuth
  ? {
      administratorLogin: sqlAdminLogin
      administratorLoginPassword: sqlAdminPassword
    }
  : {}

var entraAdminProperties = useEntraAdmin
  ? {
      administrators: {
        administratorType: 'ActiveDirectory'
        principalType: entraAdminPrincipalType
        login: empty(entraAdminName) ? entraAdminObjectId : entraAdminName
        sid: entraAdminObjectId
        tenantId: subscription().tenantId
        azureADOnlyAuthentication: useEntraOnlyAuth
      }
    }
  : {}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: sqlServerName
  location: location
  tags: tags
  properties: union(
    {
      version: '12.0'
      minimalTlsVersion: '1.2'
      publicNetworkAccess: 'Enabled'
      restrictOutboundNetworkAccess: 'Disabled'
    },
    sqlAuthProperties,
    entraAdminProperties
  )
}

// Start/end 0.0.0.0 is the well-known rule that permits Azure services, such as App Service,
// to reach the server. It does not open the server to the public internet.
resource allowAzureServicesRule 'Microsoft.Sql/servers/firewallRules@2023-08-01' = if (allowAzureServices) {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource allowClientIpRule 'Microsoft.Sql/servers/firewallRules@2023-08-01' = if (!empty(clientIpAddress)) {
  parent: sqlServer
  name: 'AllowDeploymentClientIp'
  properties: {
    startIpAddress: clientIpAddress
    endIpAddress: clientIpAddress
  }
}

resource sqlDatabase 'Microsoft.Sql/servers/databases@2023-08-01' = {
  parent: sqlServer
  name: sqlDatabaseName
  location: location
  tags: tags
  sku: selectedSku.sku
  properties: union(
    {
      collation: 'SQL_Latin1_General_CP1_CI_AS'
      maxSizeBytes: selectedSku.maxSizeBytes
      zoneRedundant: false
      requestedBackupStorageRedundancy: 'Local'
    },
    selectedSku.properties
  )
}

resource sqlDatabaseDiagnostics 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: sqlDatabase
  name: 'diag-to-log-analytics'
  properties: {
    workspaceId: logAnalyticsWorkspaceId
    logs: [
      { category: 'SQLInsights', enabled: true }
      { category: 'Errors', enabled: true }
      { category: 'Timeouts', enabled: true }
      { category: 'Blocks', enabled: true }
      { category: 'Deadlocks', enabled: true }
      { category: 'AutomaticTuning', enabled: true }
    ]
    metrics: [
      { category: 'Basic', enabled: true }
    ]
  }
}

output sqlServerName string = sqlServer.name
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output sqlDatabaseName string = sqlDatabase.name
