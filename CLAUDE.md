# Herald

Sends the Scaurz-branded sign-up verification email. One Azure Functions app (.NET 10, isolated worker) with no database and no Service Bus.

Ground rules and cross-cutting architecture are in the root `../CLAUDE.md`; this file covers project-specific detail.

## How it works

Entra External ID still generates and checks the code. Its custom authentication extension (event `EmailOtpSend`) calls `POST /email-otp-send`, and Herald sends the email through Zoho ZeptoMail, which Zoho renamed Zoho CPaaS in September 2026.

- **Entra waits at most 2 seconds**, and retries once. Herald gives up after 1.7 seconds and never retries itself.
- **Any answer other than 200 makes Entra send Microsoft's own email.** That fallback is set on the event listener in the external tenant, not in this repo. So return 200 only after ZeptoMail has accepted the email; a false success leaves the user with no email at all.
- The success action is called `continueWithDefaultBehavior`, but it means that the email has been sent.
- A user can occasionally get two emails, because of Entra's retry or the fallback. This is accepted, so don't add storage to prevent it.
- After a cold start in dev, Entra often gives up on its first call (logged by Azure as a 499) and its retry succeeds a second later. That is normal.
- `requestType` is `signIn` even for a sign-up, so never branch on it.

| Situation | Response |
|---|---|
| Missing or invalid token | 401 |
| Unreadable body, no address, or a code that isn't all digits | 400 |
| ZeptoMail refuses, fails or is too slow | 502 |
| ZeptoMail accepts | 200 |

## Structure

- `src/Herald.Function/Functions` — `EmailOtpSendFunction` (HTTP only) and `HealthFunction`
- `src/Herald.Function/EntraTokenValidator.cs` — the endpoint's only protection, since the function is anonymous
- `src/Herald.Function/ZeptoMailSender.cs` — the only code that knows about Zoho, behind `IEmailSender`
- `src/Herald.Function/Templates/VerificationEmail.html` — the approved design. Don't restyle or reword it without being asked. The `format-detection` tag asks email apps not to turn the code into a phone number link. The `<style>` block only undoes Outlook's dark mode, which lightens dark backgrounds and marks what it changed with `data-ogsb`. Keep its colours the same as the inline ones, and never move its gradients inline: in an app that darkens the text too, they would hide the code
- `tests/Herald.Tests.Integration` — black-box tests against a fake Entra and ZeptoMail
- `infra/Azure` — Bicep for Herald's Azure resources, with one parameter file per environment

## Conventions

- **Never log** the code, the email address, a token or a request or response body. `LoggingTests` checks this. Types that hold the address or code are classes rather than records, so that logging one can't print them.
- `/health/ready` loads Entra's signing keys and is also Ceremony's wake-up call. It is anonymous, so keep it cheap and never let it contact ZeptoMail.
- Theory data goes in `[InlineData]` rows, not `[MemberData]` or `[ClassData]`.
- `FunctionHost` in the tests calls the functions directly, because the Functions host isn't available there. Routes and HTTP methods are therefore not covered.

## Hosting

- Runs on the **Flex Consumption** plan, not Container Apps like Anorak's and Obsidian's functions. It was chosen on cost.
- `dev` scales to zero: `alwaysReadyInstances = 0`. **`prd` must use `alwaysReadyInstances = 1`**, because a cold start can take longer than Entra waits. Both use `maximumInstanceCount = 1`, which doesn't count always-ready instances.
- A production always-ready instance was estimated at £5 to £6.50 a month including VAT. Check the Azure pricing calculator before the first production deployment.
- The function app's name must never change, because Entra stores its URL.
- The release is a zip attached to the GitHub release, not a Docker image. `deploy.yml` takes the Bicep from `main` and the package from the release.

## Entra setup (dev)

Made by hand in the external tenant, not by Bicep:

| What | Value |
|---|---|
| App registration | `Herald Email OTP (dev)`, client ID in `infra/Azure/dev/dev.bicepparam` |
| Extension | `Herald (dev)`, `dd4dff0c-1ffe-4e3d-846e-b4cf89108bd9` |
| Listener, with the fallback on | `56377564-46b4-4b30-bfbc-94b3b931b963`, for `Scaurz Native Auth (dev)` only |

Deleting the listener turns Herald off and brings back Microsoft's email, with no code change. Do that before destroying dev for a long time: Entra would otherwise keep sending addresses and codes to a URL that someone else could claim.

## Zoho

- The account is in Zoho's **UK** region (`cpaas.zoho.uk`), and its token only works there. The token is the `ZEPTOMAIL_SEND_TOKEN` secret in Paddock's `dev` environment, which Paddock copies to Key Vault. After changing it, deploy Paddock and then Herald.
- `scaurz.com` is verified with a DKIM (TXT) and a bounce (CNAME) record in GoDaddy. The domain's DMARC policy is `reject`, so removing either record can stop emails arriving.
- Credits expire, and when they run out users get Microsoft's email. Zoho may also close an account with too many bounces or spam complaints.
- Emails to `@scaurz.com` addresses are accepted but don't show up in the mailbox, probably because a filter treats them as spoofed. Test with another provider.

## Known gaps

- "Sent" means that ZeptoMail accepted the email, not that it arrived. The fallback doesn't cover an email lost after that.
- If Ceremony gets a password reset, the same event will send this email, and "finish creating your account" will be wrong.
