@description('Azure region for the application resources.')
param location string = 'westeurope'

@minLength(3)
@maxLength(60)
@description('Globally unique name for the Linux App Service.')
param appName string

@minLength(3)
@maxLength(60)
@description('Globally unique name for the Azure Static Web App.')
param staticSiteName string

@minLength(3)
@maxLength(63)
@description('Globally unique name for the Azure SQL logical server.')
param sqlServerName string

@minLength(1)
@maxLength(128)
param sqlAdminLogin string

@secure()
@minLength(12)
param sqlAdminPassword string

@secure()
@minLength(32)
param jwtSigningKey string

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource database 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AbsenceResourcePlanning'
  location: location
  sku: {
    name: 'GP_S_Gen5_2'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 2
  }
  properties: {
    maxSizeBytes: 34359738368
    autoPauseDelay: 60
    minCapacity: json('0.5')
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    requestedBackupStorageRedundancy: 'Local'
  }
}

resource appServicePlan 'Microsoft.Web/serverfarms@2022-09-01' = {
  name: '${appName}-plan'
  location: location
  kind: 'linux'
  sku: {
    name: 'F1'
    tier: 'Free'
    size: 'F1'
    family: 'F'
    capacity: 1
  }
  properties: {
    reserved: true
  }
}

resource staticSite 'Microsoft.Web/staticSites@2022-09-01' = {
  name: staticSiteName
  location: location
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {}
}

resource apiApp 'Microsoft.Web/sites@2022-09-01' = {
  name: appName
  location: location
  kind: 'app,linux'
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      ftpsState: 'Disabled'
      http20Enabled: true
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'ConnectionStrings__DefaultConnection'
          value: 'Server=tcp:${sqlServerName}.${environment().suffixes.sqlServerHostname},1433;Initial Catalog=${database.name};Persist Security Info=False;User ID=${sqlAdminLogin};Password=${sqlAdminPassword};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'
        }
        {
          name: 'Jwt__Key'
          value: jwtSigningKey
        }
        {
          name: 'Jwt__Issuer'
          value: 'AbsenceResourcePlanning'
        }
        {
          name: 'Jwt__Audience'
          value: 'AbsenceResourcePlanningClient'
        }
        {
          name: 'Cors__AllowedOrigins__0'
          value: 'https://${staticSite.properties.defaultHostname}'
        }
      ]
    }
  }
}

output apiName string = apiApp.name
output apiUrl string = 'https://${apiApp.properties.defaultHostName}'
output apiOutboundIpAddresses array = split(apiApp.properties.outboundIpAddresses, ',')
output staticSiteName string = staticSite.name
output staticSiteUrl string = 'https://${staticSite.properties.defaultHostname}'
output databaseServer string = '${sqlServerName}.${environment().suffixes.sqlServerHostname}'
output databaseName string = database.name
