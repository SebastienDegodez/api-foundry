using System.Security.Claims;
using Foundry.Application.Access;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// What the provider sent of the current user, read from the claims of their identity (A1.7). The provider is the one that gave this identity,
/// which may not be the one the web page signs in at: inside Microcks, the person presents the token of Microcks.
/// </summary>
internal sealed class ReceivedIdentity(Func<ClaimsPrincipal> currentUser, AdmittedGitHub? github) : IReceivedIdentity
{
    public ReceivedProvider Provider() => github is not null && currentUser().HasClaim(claim => claim.Type == UserAuthorizationModule.ProviderClaim)
        ? new ReceivedProvider("github", github.Address, [.. github.Organisations.Order(StringComparer.OrdinalIgnoreCase)])
        : new ReceivedProvider("oidc", Sent(ClaimsUserAuthorization.IssuerClaim), []);

    public ReceivedPerson Person() => new(
        Sent("sub"), Sent("name") ?? currentUser().Identity?.Name, Sent(ClaimsUserAuthorization.EmailClaim),
        [.. currentUser().FindAll(ClaimsUserAuthorization.GroupsClaim).Select(group => group.Value)]);

    private string? Sent(string claim) => currentUser().FindFirst(claim)?.Value;
}

/// <summary>The GitHub the web page signs in at, by its web address, and the organisations whose members may sign in (PRD-access A1.2).</summary>
internal sealed record AdmittedGitHub(string Address, IReadOnlyCollection<string> Organisations);
