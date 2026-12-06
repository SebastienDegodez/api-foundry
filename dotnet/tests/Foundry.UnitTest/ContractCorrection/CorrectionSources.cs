using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// In-memory doubles of every gateway a contract correction reaches (port of CorrectionSources.java): those of the audit
/// (<see cref="InMemorySources"/>: Microcks, the forge's files, the team folders, the administrator's bindings, the outline
/// reader, the audit store), the team's allowed repositories, the YAML editor and the shape reader. The editor answers the
/// revised text a scenario registers for a content and records the edits it is given; any other content comes back
/// unchanged with every edit refused. The shape reader answers the shape a scenario registers for a content, an empty one
/// otherwise. The real editor is proven line by line by the infrastructure tests; the forges and Microcks by the integration
/// tests (§11 Tests). The forge that opens pull requests is not here: the pull request of a correction waits for its port.
/// </summary>
internal sealed class CorrectionSources : InMemorySources, ITeamRepositoriesGateway, IContractEditor, IContractShapes
{
    private readonly Dictionary<TeamSpaceId, List<RepositoryName>> allowed = [];
    private readonly Dictionary<string, string> revisions = [];
    private readonly Dictionary<string, ContractShape> shapes = [];
    private readonly List<string> unreadable = [];
    private readonly List<IReadOnlyList<IContractEdit>> edits = [];

    /// <summary>The text the editor answers for this content.</summary>
    public void Revise(string content, string revised) => revisions[content] = revised;

    /// <summary>A content the shape reader cannot read.</summary>
    public void Unreadable(string content) => unreadable.Add(content);

    /// <summary>The shape the shape reader answers for this content.</summary>
    public void Shape(string content, ContractShape shape) => shapes[content] = shape;

    public void Allow(TeamSpaceId teamSpaceId, RepositoryName repository)
    {
        if (!allowed.TryGetValue(teamSpaceId, out var repositories))
        {
            allowed[teamSpaceId] = repositories = [];
        }
        repositories.Add(repository);
    }

    public void Disallow(TeamSpaceId teamSpaceId) => allowed.Remove(teamSpaceId);

    public IReadOnlyList<IReadOnlyList<IContractEdit>> Edits() => [.. edits];

    public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => new(allowed.GetValueOrDefault(teamSpaceId) ?? []);

    public EditedContract Edit(string content, IReadOnlyList<IContractEdit> given)
    {
        edits.Add([.. given]);
        return revisions.TryGetValue(content, out var revised)
            ? new EditedContract(revised, [])
            : new EditedContract(content, given.ToValueList());
    }

    public ContractShape Shape(string content) =>
        unreadable.Contains(content)
            ? throw new ContractNotReadableException(ContractNotReadableReason.TooLarge)
            : shapes.GetValueOrDefault(content) ?? new ContractShape(new ContractVersion(string.Empty), new ShapeFacts([]));
}
