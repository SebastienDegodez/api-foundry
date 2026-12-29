using System.Security.Claims;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The identity of a call an agent makes for its person (A6.5): the person as their token states them, and what they ticked for the agent. It is
/// told by its authentication type, which only Foundry gives: whatever a token claims, it is never read as what an agent may do.
/// </summary>
internal static class AgentIdentity
{
    /// <summary>The authentication type of these identities.</summary>
    internal const string Type = "FoundryAgent";

    /// <summary>The identity of the agent of <paramref name="person"/>: a program, which never administers, within <paramref name="scope"/>.</summary>
    internal static ClaimsPrincipal Of(ClaimsPrincipal person, TokenScope scope)
    {
        var read = person.Identities.First();
        List<Claim> claims =
        [
            .. person.Claims.Where(claim => !ScopeClaims.IsOne(claim) && !ClaimsUserAuthorization.IsProgramMark(claim)),
            new(ClaimsUserAuthorization.ProgramClaim, "true"), .. ScopeClaims.Of(scope),
        ];
        return new ClaimsPrincipal(new ClaimsIdentity(claims, Type, read.NameClaimType, read.RoleClaimType));
    }

    internal static bool Is(ClaimsPrincipal user) => user.Identities.Any(identity => identity.AuthenticationType == Type);
}
