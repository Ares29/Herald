targetScope = 'subscription'

@description('Azure region for all resources')
param location string

@description('Environment name (e.g. dev, prd)')
param environment string

@description('Storage account redundancy SKU (e.g. Standard_LRS for dev, Standard_ZRS or Standard_GZRS for prd).')
@allowed(['Standard_LRS', 'Standard_ZRS', 'Standard_GRS', 'Standard_RAGRS', 'Standard_GZRS', 'Standard_RAGZRS'])
param storageSku string

@description('Base address of the external Entra tenant (e.g. https://scaurz.ciamlogin.com).')
param entraInstance string

@description('External Entra tenant ID. Sourced from Paddock Key Vault.')
param entraTenantId string

@description('Client ID of the custom authentication extension\'s app registration. Only tokens issued for it are accepted.')
param entraExtensionClientId string

@description('Address the verification email is sent from. Its domain must be verified in ZeptoMail.')
param emailFromAddress string

@description('Display name the verification email is sent from.')
param emailFromName string

@description('Public URL of the logo in the email.')
param emailLogoUrl string

@description('Base URL of ZeptoMail\'s API. Depends on the account\'s region, and the token only works in that region.')
param zeptoMailBaseUrl string

@description('ZeptoMail Send Mail Token. Sourced from Paddock Key Vault.')
@secure()
param zeptoMailToken string

@description('Instances that are always running, which avoids cold starts but is billed all the time. 0 allows scale to zero.')
param alwaysReadyInstances int

@description('Maximum on-demand instances. Always-ready instances don\'t count towards it.')
param maximumInstanceCount int

@description('Requests one instance handles at a time. Azure\'s default for 512 MB is only 4.')
param httpConcurrencyPerInstance int

var resourceGroupName = 'scaurz-${environment}-hrd-rg'

// Short and stable: names must be unique across all of Azure, and must give the same value on every deploy. Entra stores
// the function app's URL, so changing its name means updating the custom authentication extension too.
var uniqueSuffix = take(uniqueString(subscription().id, environment), 6)
var storageAccountName = 'scaurz${environment}hrdsa${uniqueSuffix}'
var functionAppName = 'scaurz-${environment}-hrd-fn-${uniqueSuffix}'

resource rg 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
}

module identity 'modules/identity.bicep' = {
  name: 'identity'
  scope: rg
  params: {
    location: location
    environment: environment
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  scope: rg
  params: {
    location: location
    storageAccountName: storageAccountName
    storageSku: storageSku
    identityPrincipalId: identity.outputs.principalId
    deploymentContainerName: 'deployments'
  }
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  scope: rg
  params: {
    location: location
    environment: environment
  }
}

module functionApp 'modules/function-app.bicep' = {
  name: 'functionApp'
  scope: rg
  params: {
    location: location
    environment: environment
    functionAppName: functionAppName
    identityId: identity.outputs.id
    identityClientId: identity.outputs.clientId
    storageAccountName: storage.outputs.storageAccountName
    deploymentContainerUrl: storage.outputs.deploymentContainerUrl
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    entraInstance: entraInstance
    entraTenantId: entraTenantId
    entraExtensionClientId: entraExtensionClientId
    emailFromAddress: emailFromAddress
    emailFromName: emailFromName
    emailLogoUrl: emailLogoUrl
    zeptoMailBaseUrl: zeptoMailBaseUrl
    zeptoMailToken: zeptoMailToken
    alwaysReadyInstances: alwaysReadyInstances
    maximumInstanceCount: maximumInstanceCount
    httpConcurrencyPerInstance: httpConcurrencyPerInstance
  }
}

output resourceGroupName string = rg.name
output functionAppName string = functionAppName
output functionHostName string = functionApp.outputs.hostName
