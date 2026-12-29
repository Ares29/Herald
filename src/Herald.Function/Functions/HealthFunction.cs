using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Herald.Function.Functions;

public sealed class HealthFunction
{
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configurationManager;
    private readonly ILogger<HealthFunction> _logger;

    public HealthFunction(
        ConfigurationManager<OpenIdConnectConfiguration> configurationManager,
        ILogger<HealthFunction> logger)
    {
        _configurationManager = configurationManager;
        _logger = logger;
    }

    [Function("HealthLive")]
    public IActionResult Live(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health/live")] HttpRequest request) => new NoContentResult();

    /// <summary>
    /// Loads Entra's signing keys, so it also works as a wake-up call: the next real call finds the app started and the
    /// keys cached. Anyone can call it, so it must stay cheap and never
    /// contact ZeptoMail.
    /// </summary>
    [Function("HealthReady")]
    public async Task<IActionResult> ReadyAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health/ready")] HttpRequest request)
    {
        try
        {
            await _configurationManager.GetConfigurationAsync(request.HttpContext.RequestAborted);
            return new NoContentResult();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Couldn't load Entra's signing keys");
            return new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
