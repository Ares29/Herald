param location string
param environment string
param functionAppName string
param identityId string
param identityClientId string
param storageAccountName string
param deploymentContainerUrl string
param appInsightsConnectionString string
param entraInstance string
param entraTenantId string
param entraExtensionClientId string
param emailFromAddress string
param emailFromName string
param emailLogoUrl string
param zeptoMailBaseUrl string

@secure()
param zeptoMailToken string
param alwaysReadyInstances int
param maximumInstanceCount int
param httpConcurrencyPerInstance int

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'scaurz-${environment}-hrd-plan'
  location: location
  kind: 'functionapp'
  sku: {
    name: 'FC1'
    tier: 'FlexConsumption'
  }
  properties: {
    reserved: true
  }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: functionAppName
  location: location
  kind: 'functionapp,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      minTlsVersion: '1.2'
      appSettings: [
        // AzureWebJobsStorage via managed identity — the storage account doesn't accept keys.
        {
          name: 'AzureWebJobsStorage__accountName'
          value: storageAccountName
        }
        {
          name: 'AzureWebJobsStorage__credential'
          value: 'managedidentity'
        }
        {
          name: 'AzureWebJobsStorage__clientId'
          value: identityClientId
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsightsConnectionString
        }
        {
          name: 'Entra__Instance'
          value: entraInstance
        }
        {
          name: 'Entra__TenantId'
          value: entraTenantId
        }
        {
          name: 'Entra__ExtensionClientId'
          value: entraExtensionClientId
        }
        {
          name: 'Email__FromAddress'
          value: emailFromAddress
        }
        {
          name: 'Email__FromName'
          value: emailFromName
        }
        {
          name: 'Email__LogoUrl'
          value: emailLogoUrl
        }
        {
          name: 'ZeptoMail__BaseUrl'
          value: zeptoMailBaseUrl
        }
        {
          name: 'ZeptoMail__Token'
          value: zeptoMailToken
        }
      ]
    }
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: deploymentContainerUrl
          authentication: {
            type: 'UserAssignedIdentity'
            userAssignedIdentityResourceId: identityId
          }
        }
      }
      runtime: {
        name: 'dotnet-isolated'
        version: '10.0'
      }
      scaleAndConcurrency: {
        instanceMemoryMB: 512
        maximumInstanceCount: maximumInstanceCount
        alwaysReady: alwaysReadyInstances > 0 ? [
          {
            name: 'http'
            instanceCount: alwaysReadyInstances
          }
        ] : []
        triggers: {
          http: {
            perInstanceConcurrency: httpConcurrencyPerInstance
          }
        }
      }
    }
  }
}

output hostName string = functionApp.properties.defaultHostName
