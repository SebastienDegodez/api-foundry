using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Design;

/// <summary>
/// The contracts found for a team space, the sources that did not answer, and the repository read (if any). Its static
/// <see cref="OfAsync"/> decides the sources: the contracts Test design finds are those imported into Microcks, with their owner, but those no team owns, whose operations nobody reads (A4.2),
/// and those of the repository the team declared and its administrator bound to it (§11 Isolation). A source that does not
/// answer is named, never an error: the others are listed. A contract of the repository carries the owner of the repository, and
/// <paramref name="Assigned"/> tells another one once the contract is read and names its API (A4.1).
/// </summary>
public sealed record TeamContracts(IReadOnlyList<TeamContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository, AssignedApis Assigned)
{
    /// <summary>The branch the contracts are read on.</summary>
    public const string Main = PublishedContractSources.MainBranch;

    /// <summary>The APIs private to others, whose labels and service in Microcks are not told on a contract of the repository that bears their name.</summary>
    public IReadOnlySet<ApiName> Hidden { get; private init; } = new HashSet<ApiName>();

    /// <summary>
    /// These contracts for a person of these teams, <paramref name="privates"/> being the APIs private to others (A5.3, NFR-A02): theirs in
    /// Microcks are left out, and a file of the repository that bears such a name keeps the owner of the repository, as under a name no API bears.
    /// </summary>
    public TeamContracts SeenBy(IReadOnlyCollection<TeamSpaceId> teams, IReadOnlySet<ApiName> privates)
    {
        var hidden = new HiddenApis(privates);
        List<TeamContract> seen = [.. Contracts.Where(contract => contract.Imported is not { } api || !hidden.Hide(api, contract.Owner, teams))];
        return this with
        {
            Contracts = seen,
            Assigned = Assigned.Without(privates),
            Hidden = privates.Except(seen.Select(contract => contract.Imported).OfType<ApiName>()).ToHashSet(),
        };
    }

    /// <summary>
    /// The contract of the team's declared repository at that path, read on <see cref="Main"/> (E1.9, E2.4): one read, and
    /// only when the bindings cover the repository and the team's contract pattern matches the path (§11 Isolation,
    /// deny by default). None when the path is not declared, or when the repository does not answer. Holds no port.
    /// </summary>
    public static async ValueTask<RepositoryContract?> AtAsync(
        TeamSpaceId teamSpaceId, TeamContractAsyncReads reads, Func<TeamSpaceId, RepositoryName, CancellationToken, ValueTask<bool>> covers, string path, CancellationToken cancellationToken)
    {
        if (await reads.Declared(teamSpaceId, cancellationToken) is not { } declared
            || !await covers(teamSpaceId, declared.Repository, cancellationToken)
            || !declared.Files.Matches(path))
        {
            return null;
        }
        var branch = new RepositoryBranch(declared.Repository, new BranchName(Main));
        try
        {
            return await reads.ContractAt(new ContractLocation(branch, new ContractPath(path)), cancellationToken) is { } document
                ? new RepositoryContract(document.Content, declared.Repository)
                : null;
        }
        catch (RepositoryUnavailableException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }

    /// <summary>
    /// The contracts of the team space, read through <paramref name="reads"/>, the sources that did not answer named. The
    /// bindings are read through <paramref name="covers"/>, only once a declared repository is to be read, and the domain decides
    /// whether that repository may be read. <paramref name="assigned"/> are the APIs an administrator assigned.
    /// </summary>
    public static async ValueTask<TeamContracts> OfAsync(
        TeamSpaceId teamSpaceId, TeamContractAsyncReads reads, AssignedApis assigned, Func<TeamSpaceId, RepositoryName, CancellationToken, ValueTask<bool>> covers, CancellationToken cancellationToken)
    {
        var contracts = new List<TeamContract>();
        var unreached = new List<string>();
        try
        {
            contracts.AddRange(await InMicrocksAsync(reads, cancellationToken));
        }
        catch (MicrocksUnavailableException)
        {
            unreached.Add(TeamContract.Microcks);
        }
        DeclaredContractFiles? declared = null;
        try
        {
            declared = await ReadableAsync(teamSpaceId, reads, covers, cancellationToken);
            contracts.AddRange(declared is null ? [] : await ContractFilesAsync(declared, reads, cancellationToken));
        }
        catch (RepositoryUnavailableException)
        {
            unreached.Add(TeamContract.Git);
            declared = null;
        }
        return new TeamContracts(contracts, unreached, declared?.Repository, assigned);
    }

    private static async ValueTask<List<TeamContract>> InMicrocksAsync(TeamContractAsyncReads reads, CancellationToken cancellationToken)
    {
        var contracts = new List<TeamContract>();
        foreach (var api in (await reads.Imported(cancellationToken)).Where(api => !api.Owner.IsCommon()))
        {
            contracts.AddRange(await ImportedContractAsync(reads, api, cancellationToken));
        }
        return contracts;
    }

    private static async ValueTask<IEnumerable<TeamContract>> ImportedContractAsync(
        TeamContractAsyncReads reads, OwnedApi api, CancellationToken cancellationToken)
    {
        try
        {
            return await reads.ContractOf(api.Api, cancellationToken) is { } document
                ? [new TeamContract(TeamContract.Microcks, document.Name, document.Content, api.Owner) { Imported = api.Api.Name }]
                : [];
        }
        catch (ContractNotSupportedException)
        {
            return [];
        }
    }

    private static async ValueTask<DeclaredContractFiles?> ReadableAsync(
        TeamSpaceId teamSpaceId, TeamContractAsyncReads reads, Func<TeamSpaceId, RepositoryName, CancellationToken, ValueTask<bool>> covers, CancellationToken cancellationToken) =>
        await reads.Declared(teamSpaceId, cancellationToken) is { } declared && await covers(teamSpaceId, declared.Repository, cancellationToken) ? declared : null;

    private static async ValueTask<List<TeamContract>> ContractFilesAsync(
        DeclaredContractFiles declared, TeamContractAsyncReads reads, CancellationToken cancellationToken)
    {
        var branch = new RepositoryBranch(declared.Repository, new BranchName(Main));
        var paths = (await reads.FilesOn(branch, cancellationToken))?.Paths ?? [];
        var owner = await reads.OwnerOfRepository(declared.Repository, cancellationToken);
        var contracts = new List<TeamContract>();
        foreach (var path in paths.Where(declared.Files.Matches))
        {
            var location = new ContractLocation(branch, new ContractPath(path));
            if (await reads.ContractAt(location, cancellationToken) is { } document)
            {
                contracts.Add(new TeamContract(TeamContract.Git, location.Path.Value, document.Content, owner));
            }
        }
        return contracts;
    }
}
