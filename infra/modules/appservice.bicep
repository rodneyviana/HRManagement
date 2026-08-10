metadata description = 'Linux App Service plan and web app configured for .NET 9 with a managed identity.'

@description('Azure region for the App Service resources.')
param location string

@description('Tags applied to every resource.')
param tags object

@description('Name of the App Service plan.')
param appServicePlanName string

@description('Name of the web app.')
param webAppName string

@description('App Service plan SKU. B1 is the cost-conscious training default.')
@allowed([
  'F1'
  'B1'
  'S1'
  'P0v3'
])
param appServicePlanSku string = 'B1'

@description('Fully qualified domain name of the Azure SQL logical server.')
param sqlServerFqdn string

@description('Name of the Azure SQL database.')
param sqlDatabaseName string

@description('Optional SQL authentication login. When empty, the passwordless connection string is used.')
param sqlAdminLogin string = ''

@description('Optional SQL authentication password. Flows only into the connection string setting.')
@secure()
param sqlAdminPassword string = ''

@description('Allow DatabaseInitializer to run EF Core migrations at application startup.')
param runMigrationsAtStartup bool = false

@description('Application Insights connection string.')
@secure()
param applicationInsightsConnectionString string

@description('Resource ID of the Log Analytics workspace that receives diagnostics.')
param logAnalyticsWorkspaceId string

// F1 (Free) does not support Always On.
var isFreeTier = appServicePlanSku == 'F1'

var skuTiers = {
  F1: 'Free'
  B1: 'Basic'
  S1: 'Standard'
  P0v3: 'PremiumV3'
}

var baseConnection = 'Server=tcp:${sqlServerFqdn},1433;Initial Catalog=${sqlDatabaseName};Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'

// Passwordless by default: Microsoft.Data.SqlClient resolves the web app's system-assigned
// managed identity through DefaultAzureCredential, so no secret is stored anywhere.
var sqlConnectionString = empty(sqlAdminLogin)
  ? '${baseConnection}Authentication="Active Directory Default";'
  : '${baseConnection}User ID=${sqlAdminLogin};Password=${sqlAdminPassword};'

resource appServicePlan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: appServicePlanName
  location: location
  tags: tags
  kind: 'linux'
  sku: {
    name: appServicePlanSku
    tier: skuTiers[appServicePlanSku]
  }
  properties: {
    reserved: true
  }
}

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: location
  tags: tags
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|9.0'
      alwaysOn: !isFreeTier
      minTlsVersion: '1.2'
      scmMinTlsVersion: '1.2'
      ftpsState: 'FtpsOnly'
      http20Enabled: true
      healthCheckPath: '/'
    }
  }
}

resource webAppSettings 'Microsoft.Web/sites/config@2023-12-01' = {
  parent: webApp
  name: 'appsettings'
  properties: {
    ASPNETCORE_ENVIRONMENT: 'Production'
    APPLICATIONINSIGHTS_CONNECTION_STRING: applicationInsightsConnectionString
    ApplicationInsightsAgent_EXTENSION_VERSION: '~3'
    XDT_MicrosoftApplicationInsights_Mode: 'recommended'
    Logging__LogLevel__Default: 'Information'
    'Logging__LogLevel__Microsoft.AspNetCore': 'Warning'
    HRManagement__RunMigrationsAtStartup: toLower(string(runMigrationsAtStartup))
    WEBSITE_RUN_FROM_PACKAGE: '1'
    SCM_DO_BUILD_DURING_DEPLOYMENT: 'false'
  }
}

// App Service exposes this as the configuration key ConnectionStrings:HRManagement,
// which is exactly what Program.cs reads via GetConnectionString("HRManagement").
resource webAppConnectionStrings 'Microsoft.Web/sites/config@2023-12-01' = {
  parent: webApp
  name: 'connectionstrings'
  properties: {
    HRManagement: {
      value: sqlConnectionString
      type: 'SQLAzure'
    }
  }
}

resource webAppLogs 'Microsoft.Web/sites/config@2023-12-01' = {
  parent: webApp
  name: 'logs'
  properties: {
    applicationLogs: {
      fileSystem: {
        level: 'Information'
      }
    }
    httpLogs: {
      fileSystem: {
        enabled: true
        retentionInMb: 35
        retentionInDays: 7
      }
    }
    detailedErrorMessages: {
      enabled: true
    }
    failedRequestsTracing: {
      enabled: true
    }
  }
  dependsOn: [
    webAppSettings
  ]
}

resource webAppDiagnostics 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: webApp
  name: 'diag-to-log-analytics'
  properties: {
    workspaceId: logAnalyticsWorkspaceId
    logs: [
      { category: 'AppServiceHTTPLogs', enabled: true }
      { category: 'AppServiceConsoleLogs', enabled: true }
      { category: 'AppServiceAppLogs', enabled: true }
      { category: 'AppServicePlatformLogs', enabled: true }
    ]
    metrics: [
      { category: 'AllMetrics', enabled: true }
    ]
  }
}

output webAppName string = webApp.name
output webAppDefaultHostName string = webApp.properties.defaultHostName
output webAppUrl string = 'https://${webApp.properties.defaultHostName}'
output webAppPrincipalId string = webApp.identity.principalId
output appServicePlanName string = appServicePlan.name
