using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Design;

/// <summary>
/// An API imported in Microcks as JSON (Java <c>MicrocksContractResource.ImportedApiView</c>): its name and version, the
/// team spaces it belongs to (none: common), whether it is the caller's team's own, whether the caller's team may change
/// it, and its Microcks labels. An API of no owner team that is not common has an unknown owner: no team changes it.
/// </summary>
internal sealed record ImportedApiView(
    string Name, string Version, IReadOnlyList<string> Owners, bool Common, bool Mine, bool Changeable, IReadOnlyList<string> Labels)
{
    public static ImportedApiView Of(OwnedApi owned, TeamSpaceId caller) =>
        new(owned.Api.Name.Value, owned.Api.Version.Value, [.. owned.Owner.Teams.Select(team => team.Value)],
            owned.Owner.IsCommon(), owned.Owner.Teams.Contains(caller), owned.Owner.Admits(caller), owned.Labels);
}
