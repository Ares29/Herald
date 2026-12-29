using System.Text.Json;
using Xunit;

namespace Herald.Tests.Integration.Fixture;

/// <summary>Gives each test its own Herald and its own fake Entra and ZeptoMail.</summary>
public abstract class TestFixture : IAsyncLifetime
{
    protected const string Address = "someone+test@example.com";
    protected const string Code = "01234567";
    protected const string ZeptoMailToken = "secret-send-mail-token";

    protected EntraTokens Tokens { get; } = new();

    protected FakeServer Fake { get; private set; } = null!;

    protected FunctionHost Herald { get; private set; } = null!;

    /// <summary>The Send Mail Token as set in Herald's configuration.</summary>
    protected virtual string ConfiguredZeptoMailToken => ZeptoMailToken;

    public async ValueTask InitializeAsync()
    {
        Fake = new FakeServer(Tokens);
        await Fake.StartAsync();
        Herald = new FunctionHost(Fake.Url, ConfiguredZeptoMailToken);
        await Herald.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await Herald.DisposeAsync();
        await Fake.DisposeAsync();
        Tokens.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Calls Herald as Entra does, with a valid token unless another is given.</summary>
    protected async Task<FunctionResponse> SendAsync(string? body = null, string? token = null)
    {
        // Ceremony's wake-up call comes first. It also keeps start-up time on a slow machine out of Herald's time budget.
        await Herald.GetHealthReadyAsync();

        return await Herald.PostEmailOtpSendAsync(body ?? EventJson(), $"Bearer {token ?? Tokens.Create()}");
    }

    /// <summary>Entra's event, abridged from Microsoft's event reference.</summary>
    protected static string EventJson(string? address = Address, string? code = Code) => JsonSerializer.Serialize(new
    {
        type = "microsoft.graph.authenticationEvent.emailOtpSend",
        data = new
        {
            otpContext = new { identifier = address, oneTimeCode = code },
            authenticationContext = new { correlationId = "33333333-3333-3333-3333-333333333333", requestType = "signIn" }
        }
    });
}
