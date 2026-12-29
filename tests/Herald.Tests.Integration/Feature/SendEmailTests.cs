using System.Diagnostics;
using FluentAssertions;
using Herald.Tests.Integration.Fixture;
using Xunit;

namespace Herald.Tests.Integration.Feature;

public class SendEmailTests : TestFixture
{
    [Fact]
    public async Task ValidRequest_SendsTheEmail_AndTellsEntraItWasSent()
    {
        var response = await SendAsync();

        response.Status.Should().Be(200);
        response.Body.Should().Be(
            """{"data":{"@odata.type":"microsoft.graph.OnOtpSendResponseData","actions":[{"@odata.type":"microsoft.graph.OtpSend.continueWithDefaultBehavior"}]}}""");

        var email = Fake.Emails.Should().ContainSingle().Subject;
        email.Authorization.Should().Be($"Zoho-enczapikey {ZeptoMailToken}");
        email.Body.GetProperty("from").GetProperty("address").GetString().Should().Be("no-reply@scaurz.test");
        email.Body.GetProperty("from").GetProperty("name").GetString().Should().Be("Scaurz");
        email.Body.GetProperty("to").EnumerateArray().ToList().Should().ContainSingle()
            .Which.GetProperty("email_address").GetProperty("address").GetString().Should().Be(Address);
        email.Body.GetProperty("subject").GetString().Should().Be("Your Scaurz verification code");
        email.Body.GetProperty("track_opens").GetBoolean().Should().BeFalse();
        email.Body.GetProperty("track_clicks").GetBoolean().Should().BeFalse();
        email.Body.GetProperty("htmlbody").GetString().Should()
            .Contain($">{Code}<").And.Contain("src=\"https://scaurz.test/logo.png\"").And.NotContain("{{");
    }

    [Fact]
    public async Task CodeFieldInLowerCase_IsAccepted()
    {
        // Microsoft's sample code and its reference disagree on the capitals in this name.
        var response = await SendAsync(EventJson().Replace("oneTimeCode", "onetimecode"));

        response.Status.Should().Be(200);
        Fake.Emails.Should().ContainSingle();
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("""{"data":{}}""")]
    [InlineData("""{"data":{"otpContext":{"oneTimeCode":"12345678"}}}""")]
    [InlineData("""{"data":{"otpContext":{"identifier":" ","oneTimeCode":"12345678"}}}""")]
    [InlineData("""{"data":{"otpContext":{"identifier":"someone@example.com"}}}""")]
    [InlineData("""{"data":{"otpContext":{"identifier":"someone@example.com","oneTimeCode":""}}}""")]
    [InlineData("""{"data":{"otpContext":{"identifier":"someone@example.com","oneTimeCode":"1234a678"}}}""")]
    [InlineData("""{"data":{"otpContext":{"identifier":"someone@example.com","oneTimeCode":"<b>1</b>"}}}""")]
    public async Task UnusableBody_Returns400_AndSendsNothing(string body)
    {
        var response = await SendAsync(body);

        response.Status.Should().Be(400);
        Fake.Emails.Should().BeEmpty();
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task ZeptoMailRefuses_Returns502_WithoutRetrying(int zeptoMailStatus)
    {
        Fake.ZeptoMailStatus = zeptoMailStatus;

        var response = await SendAsync();

        response.Status.Should().Be(502);
        Fake.Emails.Should().ContainSingle();
    }

    [Fact]
    public async Task ZeptoMailIsSlow_Returns502_BeforeEntraGivesUp()
    {
        await Herald.GetHealthReadyAsync();
        Fake.ZeptoMailDelay = TimeSpan.FromSeconds(10);

        var startedAt = Stopwatch.GetTimestamp();
        var response = await SendAsync();

        response.Status.Should().Be(502);
        Stopwatch.GetElapsedTime(startedAt).Should().BeLessThan(TimeSpan.FromSeconds(2));
    }
}

public class ZeptoMailTokenWithSchemeTests : TestFixture
{
    protected override string ConfiguredZeptoMailToken => $" Zoho-enczapikey {ZeptoMailToken} ";

    [Fact]
    public async Task TokenCopiedWithItsScheme_IsSentOnlyOnce()
    {
        await SendAsync();

        Fake.Emails.Should().ContainSingle().Which.Authorization.Should().Be($"Zoho-enczapikey {ZeptoMailToken}");
    }
}
