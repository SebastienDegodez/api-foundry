using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The caller of a host test while OIDC is off: the groups of the <c>Test-Groups</c> header, comma separated, else the
/// host's own (<see cref="TestIdentityOptions.Groups"/>); neither, the request is anonymous. The caller is <c>nadia</c>, or
/// the person the <c>Test-Subject</c> header names; <see cref="NoName"/>, an identity that carries no name. The
/// <c>Test-Issuer</c> header names the issuer of the identity, <c>Test-Email</c> their verified address, <c>Test-Issued-At</c> when their
/// identity was issued, none otherwise, <c>Test-Client</c> the client it was issued to, <c>Test-Agent-Space</c> the team space an agent acts for.
/// </summary>
public sealed class TestIdentity(IOptionsMonitor<TestIdentityOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<TestIdentityOptions>(options, logger, encoder)
{
    public const string Name = "Test";

    public const string Header = "Test-Groups";

    public const string SubjectHeader = "Test-Subject";

    /// <summary>The issuer of the identity (<c>iss</c>): the federated issuer of a partner company makes it a partner's (FR-603).</summary>
    public const string IssuerHeader = "Test-Issuer";

    /// <summary>The address of the person, verified by their provider (<c>email</c>, <c>email_verified</c>).</summary>
    public const string EmailHeader = "Test-Email";

    /// <summary>When the identity was issued (<c>iat</c>), in seconds since 1970.</summary>
    public const string IssuedAtHeader = "Test-Issued-At";

    /// <summary>The team space the person authorised an agent for: the call is the agent's (<c>foundry_space</c>).</summary>
    public const string AgentSpaceHeader = "Test-Agent-Space";

    /// <summary>The client the token was issued to (<c>azp</c>).</summary>
    public const string ClientHeader = "Test-Client";

    /// <summary>The <c>Test-Subject</c> of an identity that carries no name, such as a service account's token.</summary>
    public const string NoName = "-";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var groups = Request.Headers.TryGetValue(Header, out var named) ? named.ToString() : Options.Groups;
        if (groups is null)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var subject = Request.Headers.TryGetValue(SubjectHeader, out var given) ? given.ToString() : "nadia";
        var claims = groups.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(group => new Claim("groups", group))
            .Concat(subject == NoName ? [] : [new Claim("sub", subject)])
            .Concat(Request.Headers.TryGetValue(IssuerHeader, out var issuer) ? [new Claim("iss", issuer.ToString())] : [])
            .Concat(Request.Headers.TryGetValue(EmailHeader, out var email) ? [new Claim("email", email.ToString()), new Claim("email_verified", "true")] : [])
            .Concat(Request.Headers.TryGetValue(IssuedAtHeader, out var issued) ? [new Claim("iat", issued.ToString())] : [])
            .Concat(Request.Headers.TryGetValue(ClientHeader, out var client) ? [new Claim("azp", client.ToString())] : [])
            .Concat(Request.Headers.TryGetValue(AgentSpaceHeader, out var consented) ? [new Claim("foundry_space", consented.ToString())] : []);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Name, "sub", "groups"));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Name)));
    }
}

/// <summary>The groups of the host's caller when a request names none.</summary>
public sealed class TestIdentityOptions : AuthenticationSchemeOptions
{
    public string? Groups { get; set; }
}
