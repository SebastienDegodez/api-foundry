using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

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

    public ApiOwner Owner { get; }

    public IReadOnlyList<string> Labels { get; }

    /// <summary>When Microcks last imported the API's main artifact; none when Microcks gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }

    /// <summary>How Microcks serves it (FR-101): REST for every reader but the catalogue's.</summary>
    public ImportedApiProtocol Protocol { get; init; } = ImportedApiProtocol.Rest;

    /// <summary>
    /// Its bound repositories (FR-301): the repositories of its Microcks importers that an administrator bound to a team
    /// space, each once; none for a common API or one of an unknown owner (access to repositories denied by default).
    /// </summary>
    public IReadOnlyList<RepositoryName> BoundRepositories { get; init; } = [];
}
