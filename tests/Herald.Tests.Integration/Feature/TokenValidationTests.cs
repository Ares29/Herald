using FluentAssertions;
using Herald.Tests.Integration.Fixture;
using Xunit;

namespace Herald.Tests.Integration.Feature;

public class TokenValidationTests : TestFixture
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Bearer")]
    [InlineData("Bearer not-a-token")]
    [InlineData("Bearer a.b.c")]
    [InlineData("Basic dXNlcjpwYXNz")]
    public async Task NoReadableToken_IsRejected(string? authorization)
    {
        AssertRejected(await Herald.PostEmailOtpSendAsync(EventJson(), authorization));
    }

    [Theory]
    [InlineData("https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/v2.0", EntraTokens.ExtensionClientId, EntraTokens.ExtensionsServiceAppId)]
    [InlineData(EntraTokens.Issuer, "44444444-4444-4444-4444-444444444444", EntraTokens.ExtensionsServiceAppId)]
    [InlineData(EntraTokens.Issuer, EntraTokens.ExtensionClientId, "44444444-4444-4444-4444-444444444444")]
    public async Task WrongIssuerAudienceOrCaller_IsRejected(string issuer, string audience, string caller)
    {
        AssertRejected(await SendAsync(token: Tokens.Create(issuer, audience, caller)));
    }

    [Fact]
    public async Task ExpiredToken_IsRejected()
    {
        AssertRejected(await SendAsync(token: Tokens.Create(expired: true)));
    }

    [Fact]
    public async Task TokenSignedByAnotherKey_IsRejected()
    {
        AssertRejected(await SendAsync(token: Tokens.Create(signedByUnknownKey: true)));
    }

    [Fact]
    public async Task VersionOneToken_IsAccepted()
    {
        (await SendAsync(token: Tokens.Create(version: "1.0"))).Status.Should().Be(200);
    }

    [Fact]
    public async Task VersionOneToken_FromAnotherCaller_IsRejected()
    {
        AssertRejected(await SendAsync(token: Tokens.Create(version: "1.0", caller: "44444444-4444-4444-4444-444444444444")));
    }

    [Fact]
    public async Task SigningKeysUnavailable_IsRejected()
    {
        Fake.EntraIsDown = true;

        AssertRejected(await SendAsync());
    }

    private void AssertRejected(FunctionResponse response)
    {
        response.Status.Should().Be(401);
        Fake.Emails.Should().BeEmpty();
    }
}
