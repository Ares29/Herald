# Herald

Herald sends the verification email for new Scaurz accounts. Microsoft Entra External ID calls it when someone signs up, and it sends a Scaurz-branded email through Zoho ZeptoMail. If Herald fails, Entra sends Microsoft's plain email instead.

## Tech Stack

- **Framework**: .NET 10 / Azure Functions v4 (isolated worker)
- **Hosting**: Azure Functions Flex Consumption
- **Email**: Zoho ZeptoMail
- **Testing**: xUnit, FluentAssertions
- **CI/CD**: GitHub Actions

## Running Tests

```powershell
dotnet test --solution Herald.sln
```

## Configuration

| Setting | Description |
|---|---|
| `Entra:Instance`, `Entra:TenantId` | The external tenant whose tokens are accepted |
| `Entra:ExtensionClientId` | Client ID of the custom authentication extension's app registration |
| `Email:FromAddress`, `Email:FromName`, `Email:LogoUrl` | Sender and logo of the email |
| `ZeptoMail:BaseUrl` | ZeptoMail's API for the account's region |
| `ZeptoMail:Token` | Send Mail Token, from Paddock's Key Vault |

## Endpoints

- `POST /email-otp-send`: called by Entra, with a bearer token.
- `/health/live`: the service is running.
- `/health/ready`: Entra's signing keys are loaded. Also used to wake Herald.

## Versioning

The major version is controlled via `version.txt`. On each push to `main`, the pipeline auto-tags the commit:
- **PR merge**: Increments the minor version.
- **Direct push**: Increments the patch version.
