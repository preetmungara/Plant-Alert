@maxLength(12)
param prefix string = 'plantalert'

param location string = resourceGroup().location

@secure()
@minLength(12)
param sqlAdminPassword string

@secure()
@minLength(32)
param authSigningKey string

@secure()
@minLength(12)
param operatorPassword string

@secure()
@minLength(12)
param supervisorPassword string

@secure()
param webhookUrl string = ''

param imageTag string = 'latest'

var suffix = uniqueString(resourceGroup().id)
var sqlServerName = 'sql-${prefix}-${suffix}'
var keyVaultName = take('kv${prefix}${suffix}', 24)
var acrPullRoleId = '7f951dda-4ed3-4680-a7ca-43fe172d538d'
var secretsUserRoleId = '4633458b-17de-408a-b874-0521c2b3ab1b'

var secrets = union({
  'ConnectionStrings--Sql': 'Server=tcp:${sqlServerName}${environment().suffixes.sqlServerHostname},1433;Database=PlantAlert;User Id=plantadmin;Password=${sqlAdminPassword};Encrypt=True'
  'Auth--SigningKey': authSigningKey
  'Auth--Users--operator--Password': operatorPassword
  'Auth--Users--supervisor--Password': supervisorPassword
}, empty(webhookUrl) ? {} : { 'Notifications--WebhookUrl': webhookUrl })

var secretSettings = [for s in items(secrets): {
  name: replace(s.key, '--', '__')
  value: '@Microsoft.KeyVault(VaultName=${keyVaultName};SecretName=${s.key})'
}]

var site = {
  acrUseManagedIdentityCreds: true
  alwaysOn: true
  http20Enabled: true
  ftpsState: 'Disabled'
  minTlsVersion: '1.2'
}

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'log-${prefix}'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
  }
}

resource insights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-${prefix}'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
  }
}

resource registry 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: 'acr${prefix}${suffix}'
  location: location
  sku: { name: 'Basic' }
}

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  properties: {
    tenantId: tenant().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
  }
}

resource secretValues 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = [for s in items(secrets): {
  parent: keyVault
  name: s.key
  properties: { value: s.value }
}]

resource sqlServer 'Microsoft.Sql/servers@2021-11-01' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: 'plantadmin'
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
  }
}

resource sqlDatabase 'Microsoft.Sql/servers/databases@2021-11-01' = {
  parent: sqlServer
  name: 'PlantAlert'
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
}

resource sqlAllowAzureServices 'Microsoft.Sql/servers/firewallRules@2021-11-01' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: 'plan-${prefix}'
  location: location
  kind: 'linux'
  sku: { name: 'B1' }
  properties: { reserved: true }
}

resource uiApp 'Microsoft.Web/sites@2023-12-01' = {
  name: 'app-${prefix}-ui-${suffix}'
  location: location
  kind: 'app,linux,container'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: union(site, {
      linuxFxVersion: 'DOCKER|${registry.properties.loginServer}/plantalert-ui:${imageTag}'
      appSettings: [
        {
          name: 'WEBSITES_PORT'
          value: '3000'
        }
      ]
    })
  }
}

resource apiApp 'Microsoft.Web/sites@2023-12-01' = {
  name: 'app-${prefix}-api-${suffix}'
  location: location
  kind: 'app,linux,container'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: union(site, {
      linuxFxVersion: 'DOCKER|${registry.properties.loginServer}/plantalert-api:${imageTag}'
      healthCheckPath: '/health'
      appSettings: concat([
        {
          name: 'WEBSITES_PORT'
          value: '8080'
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: insights.properties.ConnectionString
        }
        {
          name: 'Cors__Origins__0'
          value: 'https://${uiApp.properties.defaultHostName}'
        }
      ], secretSettings)
    })
  }
}

resource apiPullsImages 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: registry
  name: guid(registry.id, apiApp.id, acrPullRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', acrPullRoleId)
    principalId: apiApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource uiPullsImages 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: registry
  name: guid(registry.id, uiApp.id, acrPullRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', acrPullRoleId)
    principalId: uiApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource apiReadsSecrets 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, apiApp.id, secretsUserRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', secretsUserRoleId)
    principalId: apiApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

output registryName string = registry.name
output registryLoginServer string = registry.properties.loginServer
output apiAppName string = apiApp.name
output uiAppName string = uiApp.name
output apiHost string = apiApp.properties.defaultHostName
output uiHost string = uiApp.properties.defaultHostName
