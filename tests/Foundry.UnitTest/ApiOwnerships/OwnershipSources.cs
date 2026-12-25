using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>
/// In-memory doubles of what the ownership rule reads: Microcks' imported APIs with the repository of their main
/// artifact's importer and their labels, the administrator's bindings, and the audit store; no team space has a
/// repository of contracts here. The real Microcks importers are read against a Microcks in a container by the
/// integration tests (§11 Tests).
/// </summary>
internal sealed class OwnershipSources :
    IMicrocksContractsGateway,
    ITeamBindings,
    ITeamRepositoryBindings,
    IInstanceBindings,
    ITeamSetupsGateway,
    IRepositoryContractFilesGateway,
    IRepositoryContractsGateway,
    IContractAuditsGateway
{
    public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractAt(location));

    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractOf(api));

    public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
        ValueTask.FromResult<RepositoryFiles?>(FilesOn(branch));

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    private readonly Dictionary<ApiIdentity, ImportedApi> imported = [];
    private readonly List<TeamBinding> bindings = [];
    private readonly Dictionary<TeamSpaceId, Dictionary<string, ContractAudited>> audits = [];
    private readonly Dictionary<TeamSpaceId, RepositoryName> repositoriesRead = [];

    public void ImportApi(ImportedApi api) => imported[api.Api] = api;

    public void Bind(TeamBinding binding) => bindings.Add(binding);

    public static string Content(ApiIdentity api) => "contrat " + api.DisplayName();

    public static string Artifact(ApiIdentity api) => api.Name.Value + "-" + api.Version.Value + ".yaml";

    /// <summary>The repository an API's importer reads, as a step names it.</summary>
    public static RepositoryName? Repository(string? named) =>
        string.IsNullOrWhiteSpace(named) ? null : new RepositoryName(Forge.GitHub, named);

    /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

    public IReadOnlyList<ImportedApi> ImportedApis() => [.. imported.Values];

    public ContractDocument? ContractOf(ApiIdentity api) =>
        imported.TryGetValue(api, out var found) ? new ContractDocument(Artifact(found.Api), Content(found.Api)) : null;

    public ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new(new BoundRepositories(bindings.Where(binding => binding.TeamSpace == teamSpaceId).Select(binding => binding.Scope)));

    public async ValueTask<bool> CoversAsync(TeamSpaceId teamSpaceId, RepositoryName repository, CancellationToken cancellationToken) =>
        (await RepositoriesOfAsync(teamSpaceId, cancellationToken)).Covers(repository);

    public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => new(new RepositoryOwners(bindings));

    public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => throw new NotSupportedException("no team space is set up in these scenarios");

    public ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult<SetupState>(SetupState.FirstLaunch);

    public ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult<TeamSetup?>(null);

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken) =>
        throw new NotSupportedException("no team space is set up in these scenarios");

    public static RepositoryFiles? FilesOn(RepositoryBranch branch) => null;

    public static ContractDocument? ContractAt(ContractLocation location) => null;

    public void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited)
    {
        if (source == SourceKind.Git)
        {
            Remember(teamSpaceId, readFrom);
        }
        if (!audits.TryGetValue(teamSpaceId, out var space))
        {
            audits[teamSpaceId] = space = [];
        }
        space.Where(previous => previous.Value.Source() == source).Select(previous => previous.Key).ToList().ForEach(key => space.Remove(key));
        audited.ToList().ForEach(audit => space[audit.Key()] = audit);
    }

    public AuditsKept Kept(TeamSpaceId teamSpaceId) =>
        new(audits.TryGetValue(teamSpaceId, out var space) ? [.. space.Values] : [], repositoriesRead.GetValueOrDefault(teamSpaceId));

    public ValueTask ReplaceAsync(
        TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken)
    {
        Replace(teamSpaceId, source, readFrom, audited);
        return ValueTask.CompletedTask;
    }

    public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Kept(teamSpaceId));

    private void Remember(TeamSpaceId teamSpaceId, RepositoryName? readFrom)
    {
        if (readFrom is null)
        {
            repositoriesRead.Remove(teamSpaceId);
            return;
        }
        repositoriesRead[teamSpaceId] = readFrom;
    }
}
