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

    /// <summary>The claim of what the agent administers (A6.8).</summary>
    private const string Charge = "foundry_agent_administers";

    /// <summary>The identity of the agent of <paramref name="person"/>: a program, within <paramref name="rights"/>, which are those that count now.</summary>
    internal static ClaimsPrincipal Of(ClaimsPrincipal person, AgentRights rights)
    {
        var read = person.Identities.First();
        List<Claim> claims =
        [
            .. person.Claims.Where(claim => !ScopeClaims.IsOne(claim) && !IsCharge(claim) && !ClaimsUserAuthorization.IsProgramMark(claim)),
            new(ClaimsUserAuthorization.ProgramClaim, "true"), .. ScopeClaims.Of(rights.Scope), .. ChargeOf(rights),
        ];
        return new ClaimsPrincipal(new ClaimsIdentity(claims, Type, read.NameClaimType, read.RoleClaimType));
    }

    /// <summary>What the agent administers; none when it was given nothing, or for an identity that is not one of an agent.</summary>
    internal static AgentCharge? ChargeIn(ClaimsPrincipal user) => Is(user) ? AgentCharge.Read(user.FindFirst(Charge)?.Value) : null;

    private static IEnumerable<Claim> ChargeOf(AgentRights rights) => rights.Administration is { } given ? [new(Charge, given.Charge.Text)] : [];

    /// <summary>Whether this claim has the name of a charge, whatever its case: one the token of the person carries is dropped.</summary>
    private static bool IsCharge(Claim claim) => claim.Type.Equals(Charge, StringComparison.OrdinalIgnoreCase);

    internal static bool Is(ClaimsPrincipal user) => user.Identities.Any(identity => identity.AuthenticationType == Type);
}
