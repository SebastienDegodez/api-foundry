using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// An API imported into Microcks: the repositories its importer reads (when linked or not to the API), and its labels.
/// </summary>
public sealed record ImportedApi(
    ApiIdentity Api,
    IReadOnlyList<RepositoryName> Repositories,
    IReadOnlyList<string> Labels,
    IReadOnlyList<RepositoryName> UnlinkedRepositories)
{
    public ImportedApi(ApiIdentity api, IReadOnlyList<RepositoryName> repositories, IReadOnlyList<string> labels)
        : this(api, repositories, labels, [])
    {
    }

    public static ImportedApi Of(ApiIdentity api) => new(api, [], []);
}
