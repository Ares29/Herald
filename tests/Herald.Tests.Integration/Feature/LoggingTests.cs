using FluentAssertions;
using Herald.Tests.Integration.Fixture;
using Xunit;

namespace Herald.Tests.Integration.Feature;

public class LoggingTests : TestFixture
{
    [Fact]
    public async Task NoOutcome_LogsTheCodeTheAddressOrAToken()
    {
        var validToken = Tokens.Create();
        var rejectedToken = Tokens.Create(audience: "44444444-4444-4444-4444-444444444444");

        (await SendAsync(token: validToken)).Status.Should().Be(200);
        (await SendAsync(token: rejectedToken)).Status.Should().Be(401);
        (await SendAsync(EventJson(code: $"{Code}x"), validToken)).Status.Should().Be(400);
        (await SendAsync($"{{\"data\":\"{Address} {Code}\"}}", validToken)).Status.Should().Be(400);

        Fake.ZeptoMailStatus = 400;
        Fake.ZeptoMailResponse = $$"""{"data":{"error_code":"TM_3004","message":"Can't send to {{Address}}"},"message":"error"}""";
        (await SendAsync(token: validToken)).Status.Should().Be(502);

        Herald.Logs.Lines.Should().Contain(line => line.Contains("TM_3004"), "a failure has to say why");
        foreach (var secret in new[] { Code, Address, ZeptoMailToken, validToken, rejectedToken })
        {
            Herald.Logs.Lines.Should().NotContain(line => line.Contains(secret));
        }
    }
}
