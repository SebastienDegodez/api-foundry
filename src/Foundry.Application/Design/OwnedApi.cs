using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>An imported API and who owns it (API ownership rule, §11 Isolation).</summary>
public sealed record OwnedApi
{
    public OwnedApi(ApiIdentity api, ApiOwner owner, IReadOnlyList<string> labels)
    {
        Api = api;
        Owner = owner;
        Labels = [.. labels];
    }

    public ApiIdentity Api { get; }

    /// <summary>That of its name: every version has the one of the most recent (A4.2).</summary>
    public ApiOwner Owner { get; private init; }

    public IReadOnlyList<string> Labels { get; }

    /// <summary>When Microcks last imported the API's main artifact; none when Microcks gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }

    /// <summary>How Microcks serves it (FR-101): REST for every reader but the catalogue's.</summary>
    public ImportedApiProtocol Protocol { get; init; } = ImportedApiProtocol.Rest;

    /// <summary>
    /// Its bound repositories (FR-301): the repositories of its Microcks importers that an administrator bound to a team
    /// space, each once; none for one without owner or of an unknown owner (access to repositories denied by default).
    /// </summary>
    public IReadOnlyList<RepositoryName> BoundRepositories { get; init; } = [];

    /// <summary>Every repository its importers read, bound or not (A2.8).</summary>
    public IReadOnlyList<RepositoryName> ReadRepositories { get; init; } = [];

    /// <summary>The repositories its importers lost their link to (A2.8).</summary>
    public IReadOnlyList<RepositoryName> UnlinkedRepositories { get; init; } = [];

    /// <summary>The files its importers read in its bound repositories, never another one (EP-007).</summary>
    public IReadOnlyList<PublishedContractFile> ContractFiles { get; init; } = [];

    /// <summary>
    /// The owned view of an imported API (API ownership rule, §11 Isolation): its owner is the teams its importer's bound
    /// repositories are bound to, and an unlinked repository adds its teams too, unless an administrator assigned the API (A4.1); its
    /// bound repositories are those with a team, whoever owns the API.
    /// </summary>
    public static OwnedApi Of(ImportedApi imported, Func<RepositoryName, ApiOwner> ownerOf, AssignedApis assigned)
    {
        var bound = imported.Repositories.Where(repository => ownerOf(repository).Teams.Count > 0).ToList();
        var owner = ApiOwner.OfImporter(TeamsOf(imported.Repositories, ownerOf), TeamsOf(imported.UnlinkedRepositories, ownerOf));
        return new OwnedApi(imported.Api, assigned.OwnerOf(imported.Api.Name, owner), imported.Labels)
        {
            ImportedAt = imported.ImportedAt,
            Protocol = imported.Protocol,
            BoundRepositories = bound,
            ReadRepositories = imported.Repositories,
            UnlinkedRepositories = imported.UnlinkedRepositories,
            ContractFiles = [.. imported.ContractFiles.Where(file => bound.Contains(file.Repository))],
        };
    }

    /// <summary>
    /// One owner per API name (A4.2): every version has that of the most recent one, whatever its protocol, the only version the catalogue
    /// lists. Another version uploaded by hand, or left in another repository, opens the API to nobody.
    /// </summary>
    public static IReadOnlyList<OwnedApi> OneOwnerPerName(IReadOnlyList<OwnedApi> versions)
    {
        var owners = versions.GroupBy(owned => owned.Api.Name).ToDictionary(name => name.Key,
            name => name.MaxBy(owned => new ImportedVersion(owned.Api.Version, owned.ImportedAt), ImportedVersion.Precedence)!.Owner);
        return [.. versions.Select(owned => owned with { Owner = owners[owned.Api.Name] })];
    }

    /// <summary>The owner of this imported API among those listed; refused when Microcks no longer holds it.</summary>
    public static ApiOwner OfImported(IEnumerable<OwnedApi> imported, ApiIdentity api) =>
        imported.FirstOrDefault(owned => owned.Api == api)?.Owner ?? throw new ImportedApiNotFoundException(api);

    /// <summary>
    /// Refuses a change of an API by a team its owner does not admit (API ownership rule, §11 Isolation): the owner of its name, so that a
    /// version Microcks does not hold yet is refused as the others; a name Microcks does not hold is admitted. So is every change while
    /// Microcks does not answer: a proposal then opened goes no further if no team owns the API (<c>ChangeableProposals</c>).
    /// </summary>
    public static async ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ApiIdentity api, Func<ValueTask<IReadOnlyList<OwnedApi>>> served)
    {
        IReadOnlyList<OwnedApi> held;
        try
        {
            held = await served();
        }
        catch (MicrocksUnavailableException)
        {
            return;
        }

        held.FirstOrDefault(owned => owned.Api.Name == api.Name)?.Owner.RequireChangeBy(teamSpaceId, api);
    }

    private static List<TeamSpaceId> TeamsOf(IEnumerable<RepositoryName> repositories, Func<RepositoryName, ApiOwner> ownerOf) =>
        [.. repositories.Distinct().SelectMany(repository => ownerOf(repository).Teams)];
}
