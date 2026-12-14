@minLength(3)
@maxLength(63)
param sqlServerName string

@minLength(1)
@description('The API App Service outbound IP addresses from the main deployment output.')
param apiOutboundIpAddresses array

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' existing = {
  name: sqlServerName
  scope: resourceGroup()
}

resource sqlFirewallRules 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = [for (ipAddress, index) in apiOutboundIpAddresses: {
  parent: sqlServer
  name: 'api-app-${index}'
  properties: {
    startIpAddress: ipAddress
    endIpAddress: ipAddress
  }
}]
