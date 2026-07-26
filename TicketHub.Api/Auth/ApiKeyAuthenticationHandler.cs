using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TicketHub.Api.Auth;

/// <summary>
/// Minimal API-key authentication so the API demonstrates a real auth boundary
/// (401s, [Authorize]) without pulling in a full identity provider for a demo project.
/// </summary>
public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration)
    : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyAuthenticationOptions.HeaderName, out var providedKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("Missing X-Api-Key header."));
        }

        var expectedKey = configuration["ApiKey"];
        if (string.IsNullOrEmpty(expectedKey) || providedKey != expectedKey)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, "demo-client"),
        ], ApiKeyAuthenticationOptions.SchemeName);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), ApiKeyAuthenticationOptions.SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
