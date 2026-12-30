using Foundry.Application.ImportedApis;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Design;

/// <summary>
/// An API imported in Microcks as JSON: its name and version, the team spaces it belongs to (none: without owner, <c>common</c>), whether it
/// is the caller's team's own, whether the caller's team may change it, and its Microcks labels. No team changes an API of
/// no owner team, whether it has none or its owner is unknown (not <c>common</c>). <c>events</c> tells an API of messages (AsyncAPI, E1.11), <c>graphQl</c> one of a GraphQL schema, <c>grpc</c> a gRPC service.
/// </summary>
internal sealed record ImportedApiView(
    string Name, string Version, IReadOnlyList<string> Owners, bool Common, bool Mine, bool Changeable, IReadOnlyList<string> Labels, bool Events, bool GraphQl, bool Grpc)
{
    public static ImportedApiView Of(ImportedApiOwnership owned, TeamSpaceId caller) =>
        new(owned.Api.Name.Value, owned.Api.Version.Value, [.. owned.Owner.Teams.Select(team => team.Value)],
            owned.Owner.IsCommon(), owned.Owner.Teams.Contains(caller), owned.Owner.Admits(caller), owned.Labels, owned.Events, owned.GraphQl, owned.Grpc);
}
