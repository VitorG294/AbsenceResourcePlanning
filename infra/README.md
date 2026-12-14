# Azure deployment

The template provisions an Azure SQL Database free tier database, a Linux App Service F1 plan for the API, and a Free Azure Static Web App for the client. The SQL database pauses at the free monthly compute limit instead of allowing paid overages. Free-tier eligibility and service limits can change; confirm the cost summary in the Azure portal before deployment. Free hosting has no production SLA.

## Provision

Create an Azure subscription and a resource group in West Europe, then run `infra/main.bicep` as a resource-group deployment. Azure CLI commands:

```powershell
az login
az account set --subscription <subscription-id>
az group create --name <resource-group> --location westeurope
$env:SQL_ADMIN_PASSWORD = Read-Host "SQL administrator password"
$env:JWT_SIGNING_KEY = Read-Host "JWT signing key (32+ characters)"
az deployment group create --resource-group <resource-group> --template-file infra/main.bicep --parameters appName=<unique-api-name> staticSiteName=<unique-static-site-name> sqlServerName=<unique-sql-name> sqlAdminLogin=<sql-login> sqlAdminPassword="$env:SQL_ADMIN_PASSWORD" jwtSigningKey="$env:JWT_SIGNING_KEY"
```

Choose unique lowercase names for the API app, static site, and SQL server. Use a strong SQL password without semicolons so it can safely be placed in the connection string. The SQL and JWT values are secure Bicep parameters and are not written to this repository.

The API App Service is restricted to HTTPS. Because App Service outbound IPs are only known after the app is created, apply `infra/sql-firewall-rules.bicep` after the main deployment using the `apiOutboundIpAddresses` output. This limits SQL access to the API app's outbound addresses instead of enabling access from all Azure services. The database uses the Azure SQL free limit's `AutoPause` behavior; the API will not be available while the database is paused at its monthly limit.

After the main deployment, retrieve the outbound IPs and apply the SQL firewall rules:

```powershell
$deployment = az deployment group show --resource-group <resource-group> --name <deployment-name> | ConvertFrom-Json
$apiIps = ConvertTo-Json -InputObject @($deployment.properties.outputs.apiOutboundIpAddresses.value) -Compress
az deployment group create --resource-group <resource-group> --name api-sql-firewall --template-file infra/sql-firewall-rules.bicep --parameters sqlServerName=<sql-server-name> "apiOutboundIpAddresses=$apiIps"
az webapp restart --resource-group <resource-group> --name <api-app-name>
```

The API may fail its first startup while the SQL firewall is not yet configured; restart it after the firewall deployment.

## Configure GitHub deployment

After provisioning, add these repository settings:

| Name | Type | Value |
| --- | --- | --- |
| `AZURE_API_URL` | Variable | The Bicep output `apiUrl` |
| `AZURE_WEBAPP_NAME` | Variable | The Bicep output `apiName` |
| `AZURE_WEBAPP_PUBLISH_PROFILE` | Secret | The API App Service publish profile |
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | Secret | The Static Web App deployment token |

The `Deploy` workflow deploys the API and frontend on pushes to `master`; it can also be started manually. The API applies EF migrations during startup. Set these GitHub values only after the app and database exist. Do not commit publish profiles, passwords, JWT keys, or deployment tokens.
