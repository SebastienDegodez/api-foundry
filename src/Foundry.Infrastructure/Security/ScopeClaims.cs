using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The limits Foundry writes in an identity it builds itself, for a personal token (<see cref="PersonalTokenIdentity"/>) or for an agent
/// (<see cref="AgentIdentity"/>): a team space and a permission. They are read from these identities alone.
/// </summary>
internal static class ScopeClaims
{
    private const string Space = "foundry_token_space";
    private const string Permission = "foundry_token_permission";

    internal static IEnumerable<Claim> Of(TokenScope scope) =>
        [new(Space, scope.Space.Value), new(Permission, ((int)scope.Permission).ToString(CultureInfo.InvariantCulture))];

    /// <summary>Whether this claim has the name of a limit, whatever its case.</summary>
    internal static bool IsOne(Claim claim) =>
        claim.Type.Equals(Space, StringComparison.OrdinalIgnoreCase) || claim.Type.Equals(Permission, StringComparison.OrdinalIgnoreCase);

    /// <summary>The limits of this identity; none for one Foundry did not build.</summary>
    /// <exception cref="PersonalTokenRefusedException">Its limits cannot be read, or it is mixed with another identity: it opens nothing.</exception>
    internal static TokenScope? In(ClaimsPrincipal user)
    {
        if (!user.Identities.Any(identity => identity.AuthenticationType is PersonalTokenIdentity.Type or AgentIdentity.Type))
        {
            return null;
        }

        return user.Identities.Count() == 1 && user.FindFirst(Space)?.Value is { } space && TeamSpaceId.IsTeamSpace(space)
            && int.TryParse(user.FindFirst(Permission)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var permission)
            && Enum.IsDefined((TokenAbility)permission)
            ? new TokenScope(new TeamSpaceId(space), (TokenAbility)permission)
            : throw new PersonalTokenRefusedException();
    }
}
