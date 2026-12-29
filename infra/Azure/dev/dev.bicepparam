using '../main.bicep'

param location = 'uksouth'
param environment = 'dev'
param storageSku = 'Standard_LRS'
param alwaysReadyInstances = 0
param maximumInstanceCount = 1
param httpConcurrencyPerInstance = 16
param entraInstance = 'https://scaurz.ciamlogin.com'

// Client ID of the 'Herald Email OTP (dev)' app registration in the external tenant. Not a secret.
param entraExtensionClientId = 'ccf8651e-7bfa-4f8a-9b49-6e3a36b1f74d'

// Sourced from the Paddock Key Vault.
// Populated by the CI/CD pipeline at deploy time — do not hardcode here.
param entraTenantId = readEnvironmentVariable('ENTRA_TENANT_ID')
