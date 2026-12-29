using '../main.bicep'

param location = 'uksouth'
param environment = 'dev'
param storageSku = 'Standard_LRS'
param alwaysReadyInstances = 0
param maximumInstanceCount = 1
param httpConcurrencyPerInstance = 16
param entraInstance = 'https://scaurz.ciamlogin.com'

// Not a secret. The extension can only be created once Herald has a URL, so the first deploy uses this all-zero
// placeholder, which rejects every call. Replace it with the client ID of the extension's app registration, then redeploy.
param entraExtensionClientId = '00000000-0000-0000-0000-000000000000'

// Sourced from the Paddock Key Vault.
// Populated by the CI/CD pipeline at deploy time — do not hardcode here.
param entraTenantId = readEnvironmentVariable('ENTRA_TENANT_ID')
