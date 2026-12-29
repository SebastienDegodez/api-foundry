using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The names of the APIs a person must not know to exist, as the last pass of the catalogue tells them, first-class collection: those
/// private to teams of which they are none (A5.3, NFR-A02). The owner Microcks tells now decides before that pass: an API imported again,
/// or whose repository changed team, is seen by its team without waiting for the next one.
/// </summary>
public sealed class HiddenApis(IReadOnlySet<ApiName> names)
{
    /// <summary>Whether this API, of this owner now, is hidden from a person of these teams.</summary>
    public bool Hide(ApiName api, ApiOwner owner, IReadOnlyCollection<TeamSpaceId> teams) =>
        names.Contains(api) && owner.FirstTeamAmong(teams) is null;

    /// <summary>
    /// Refuses one of them as an API Microcks does not hold. Asked once Microcks told the owner, and before that owner refuses
    /// anything: any other order tells a hidden API from an absent one.
    /// </summary>
    public void RequireSeen(ApiIdentity api, ApiOwner owner, IReadOnlyCollection<TeamSpaceId> teams)
    {
        if (Hide(api.Name, owner, teams))
        {
            throw new ImportedApiNotFoundException(api);
        }
    }
}
