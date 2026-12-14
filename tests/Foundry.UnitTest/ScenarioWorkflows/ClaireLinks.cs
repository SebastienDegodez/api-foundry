using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The links of the <c>.foundry/dictionaries/links.yaml</c> of Claire's team (internal gateway, in-memory by policy);
/// another team space has none. The file-system reader is proven by the infrastructure tests and the walking skeleton.
/// </summary>
internal sealed class ClaireLinks(TeamSpaceId teamSpaceId) : ITeamLinkFilesGateway
{
    private readonly List<ITeamLinkFilesGateway.DeclaredLink> links = [];

    internal void Link(string operation, string target, string parameter, string expression) =>
        links.Add(new ITeamLinkFilesGateway.DeclaredLink(operation, target, new OrderedDictionary<string, string?> { [parameter] = expression }));

    public IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink> Links(TeamSpaceId teamSpace) => teamSpaceId.Equals(teamSpace) ? [.. links] : [];

    public ValueTask<IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink>> LinksAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Links(teamSpace));
}
