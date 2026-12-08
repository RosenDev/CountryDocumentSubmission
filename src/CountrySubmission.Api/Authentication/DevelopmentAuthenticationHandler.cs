using System.Security.Claims;
using System.Text.Encodings.Web;
using CountrySubmission.Application.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace CountrySubmission.Api.Authentication;

/// <summary>
/// Identifies the caller from the <c>X-User-Id</c> header. It proves nothing about who is calling, which is why it
/// is only registered for local development and tests. The header carries an identity only: roles and countries
/// always come from the database.
/// </summary>
public sealed class DevelopmentAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    ICountryDirectory directory)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    public const string SchemeName = "Development";
    public const string HeaderName = "X-User-Id";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var header))
        {
            return AuthenticateResult.NoResult();
        }

        if (!Guid.TryParse(header.ToString(), out var userId))
        {
            return AuthenticateResult.Fail($"{HeaderName} is not a valid identifier.");
        }

        var user = await directory.FindUserAsync(userId, Context.RequestAborted);
        if (user is null)
        {
            return AuthenticateResult.Fail("Unknown user.");
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.DisplayName)],
            SchemeName);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}
