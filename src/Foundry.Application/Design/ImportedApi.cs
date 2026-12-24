using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// An API imported into Microcks: the repositories its importer reads (when linked or not to the API, each listed once), and its labels.
/// </summary>
public sealed record ImportedApi
{
    public ImportedApi(ApiIdentity api, IReadOnlyList<RepositoryName> repositories, IReadOnlyList<string> labels, IReadOnlyList<RepositoryName> unlinkedRepositories)
    {
        Api = api;
        Repositories = [.. repositories.Distinct()];
        Labels = [.. labels];
        UnlinkedRepositories = [.. unlinkedRepositories.Distinct()];
    }

    /// <summary>An API whose importers all still name it.</summary>
    public ImportedApi(ApiIdentity api, IReadOnlyList<RepositoryName> repositories, IReadOnlyList<string> labels)
        : this(api, repositories, labels, [])
    {
    }

    public ApiIdentity Api { get; }

    public IReadOnlyList<RepositoryName> Repositories { get; }

    public IReadOnlyList<string> Labels { get; }

    public IReadOnlyList<RepositoryName> UnlinkedRepositories { get; }

    /// <summary>When Microcks last imported the API's main artifact; none when Microcks gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }

    /// <summary>How Microcks serves it: REST unless the catalogue's reading tells otherwise (FR-101).</summary>
    public ImportedApiProtocol Protocol { get; init; } = ImportedApiProtocol.Rest;

    /// <summary>The files its main-artifact importers read, those of the active ones first (EP-007); none for an address that names no file.</summary>
    public IReadOnlyList<PublishedContractFile> ContractFiles { get; init; } = [];

    /// <summary>An API imported without a repository (an uploaded file), without label.</summary>
    public static ImportedApi Of(ApiIdentity api) => new(api, [], []);
}
