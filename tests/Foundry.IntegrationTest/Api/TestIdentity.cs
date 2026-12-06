using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The caller of a host test, as Java's <c>@TestSecurity(user, roles)</c> gives it while OIDC is off
/// (<c>%test.quarkus.oidc.tenant-enabled=false</c>): the groups of the <c>Test-Groups</c> header, comma separated, else the
/// host's own (<see cref="TestIdentityOptions.Groups"/>); neither, the request is anonymous.
/// </summary>
public sealed class TestIdentity(IOptionsMonitor<TestIdentityOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<TestIdentityOptions>(options, logger, encoder)
{
    public const string Name = "Test";

    public const string Header = "Test-Groups";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var groups = Request.Headers.TryGetValue(Header, out var named) ? named.ToString() : Options.Groups;
        if (groups is null)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = groups.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(group => new Claim("groups", group))
            .Prepend(new Claim("sub", "nadia"));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Name, "sub", "groups"));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Name)));
    }
}

/// <summary>The groups of the host's caller when a request names none.</summary>
public sealed class TestIdentityOptions : AuthenticationSchemeOptions
{
    public string? Groups { get; set; }
}
