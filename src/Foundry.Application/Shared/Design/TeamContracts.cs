using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The contracts found for a team space, the sources that did not answer, and the repository read (if any). Its static
/// <see cref="Of"/> decides the sources: the contracts Test design finds are those imported into Microcks, with their owner,
/// and those of the repository the team declared and its administrator bound to it (§11 Isolation). A source that does not
/// answer is named, never an error: the others are listed.
/// </summary>
public sealed record TeamContracts(IReadOnlyList<TeamContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository)
{
    /// <summary>The branch the contracts are read on.</summary>
    public const string Main = "main";

    /// <summary>
    /// The contracts of the team space, read through <paramref name="reads"/>, the sources that did not answer named. The
    /// bindings are read through <paramref name="bound"/>, only once a declared repository is to be read, and the domain decides
    /// whether that repository may be read.
    /// </summary>
    public static TeamContracts Of(TeamSpaceId teamSpaceId, TeamContractReads reads, Func<TeamSpaceId, BoundRepositories> bound)
    {
        var contracts = new List<TeamContract>();
        var unreached = new List<string>();
        try
        {
            contracts.AddRange(InMicrocks(reads));
        }
        catch (MicrocksUnavailableException)
        {
            unreached.Add(TeamContract.Microcks);
        }
        DeclaredContractFiles? declared = null;
        try
        {
            declared = Readable(teamSpaceId, reads, bound);
            contracts.AddRange(declared is null ? [] : ContractFiles(declared, reads));
        }
        catch (RepositoryUnavailableException)
        {
            unreached.Add(TeamContract.Git);
            declared = null;
        }
        return new TeamContracts(contracts, unreached, declared?.Repository);
    }

    /// <summary>
    /// The contract of the team's declared repository at that path, read on <see cref="Main"/> (E1.9, E2.4): one read, and
    /// only when the bindings cover the repository and the team's contract pattern matches the path (§11 Isolation,
    /// deny by default). None when the path is not declared, or when the repository does not answer. Holds no port.
    /// </summary>
    public static RepositoryContract? At(
        TeamSpaceId teamSpaceId, TeamContractReads reads, Func<TeamSpaceId, BoundRepositories> bound, string path)
    {
        if (reads.Declared(teamSpaceId) is not { } declared
            || !bound(teamSpaceId).Covers(declared.Repository)
            || !declared.Files.Matches(path))
        {
            return null;
        }
        var branch = new RepositoryBranch(declared.Repository, new BranchName(Main));
        try
        {
            return reads.ContractAt(new ContractLocation(branch, new ContractPath(path))) is { } document
                ? new RepositoryContract(document.Content, declared.Repository)
                : null;
        }
        catch (RepositoryUnavailableException)
        {
            return null;
        }
    }

    /// <summary>The async twin of <see cref="At"/>: the same decisions over reads that do not block.</summary>
    public static async ValueTask<RepositoryContract?> AtAsync(
        TeamSpaceId teamSpaceId, TeamContractAsyncReads reads, Func<TeamSpaceId, BoundRepositories> bound, string path, CancellationToken cancellationToken)
    {
        if (await reads.Declared(teamSpaceId, cancellationToken) is not { } declared
            || !bound(teamSpaceId).Covers(declared.Repository)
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
        {
            return null;
        }
    }

    /// <summary>The async twin of <see cref="Of"/>: the same decisions over reads that do not block.</summary>
    public static async ValueTask<TeamContracts> OfAsync(
        TeamSpaceId teamSpaceId, TeamContractAsyncReads reads, Func<TeamSpaceId, BoundRepositories> bound, CancellationToken cancellationToken)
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
            declared = await ReadableAsync(teamSpaceId, reads, bound, cancellationToken);
            contracts.AddRange(declared is null ? [] : await ContractFilesAsync(declared, reads, cancellationToken));
        }
        catch (RepositoryUnavailableException)
        {
            unreached.Add(TeamContract.Git);
            declared = null;
        }
        return new TeamContracts(contracts, unreached, declared?.Repository);
    }

    private static async ValueTask<List<TeamContract>> InMicrocksAsync(TeamContractAsyncReads reads, CancellationToken cancellationToken)
    {
        var contracts = new List<TeamContract>();
        foreach (var api in await reads.Imported(cancellationToken))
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
                ? [new TeamContract(TeamContract.Microcks, document.Name, document.Content, api.Owner)]
                : [];
        }
        catch (ContractNotSupportedException)
        {
            return [];
        }
    }

    private static async ValueTask<DeclaredContractFiles?> ReadableAsync(
        TeamSpaceId teamSpaceId, TeamContractAsyncReads reads, Func<TeamSpaceId, BoundRepositories> bound, CancellationToken cancellationToken) =>
        await reads.Declared(teamSpaceId, cancellationToken) is { } declared && bound(teamSpaceId).Covers(declared.Repository) ? declared : null;

    private static async ValueTask<List<TeamContract>> ContractFilesAsync(
        DeclaredContractFiles declared, TeamContractAsyncReads reads, CancellationToken cancellationToken)
    {
        var branch = new RepositoryBranch(declared.Repository, new BranchName(Main));
        var paths = (await reads.FilesOn(branch, cancellationToken))?.Paths ?? [];
        var owner = reads.OwnerOfRepository(declared.Repository);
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

    private static List<TeamContract> InMicrocks(TeamContractReads reads) =>
        [.. reads.Imported().SelectMany(api => ImportedContract(reads, api))];

    private static IEnumerable<TeamContract> ImportedContract(TeamContractReads reads, OwnedApi api)
    {
        try
        {
            return reads.ContractOf(api.Api) is { } document
                ? [new TeamContract(TeamContract.Microcks, document.Name, document.Content, api.Owner)]
                : [];
        }
        catch (ContractNotSupportedException)
        {
            return [];
        }
    }

    private static DeclaredContractFiles? Readable(
        TeamSpaceId teamSpaceId, TeamContractReads reads, Func<TeamSpaceId, BoundRepositories> bound) =>
        reads.Declared(teamSpaceId) is { } declared && bound(teamSpaceId).Covers(declared.Repository) ? declared : null;

    private static List<TeamContract> ContractFiles(DeclaredContractFiles declared, TeamContractReads reads)
    {
        var branch = new RepositoryBranch(declared.Repository, new BranchName(Main));
        var paths = reads.FilesOn(branch)?.Paths ?? [];
        var owner = reads.OwnerOfRepository(declared.Repository);
        return [.. paths.Where(declared.Files.Matches).Select(path => Read(reads, new ContractLocation(branch, new ContractPath(path)), owner)).OfType<TeamContract>()];
    }

    private static TeamContract? Read(TeamContractReads reads, ContractLocation location, ApiOwner owner) =>
        reads.ContractAt(location) is { } document ? new TeamContract(TeamContract.Git, location.Path.Value, document.Content, owner) : null;
}
