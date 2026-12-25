using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language: an API Microcks serves and who owns it (API ownership rule, §11 Isolation): its owner, its labels,
/// how Microcks serves it, when it was last imported (none when Microcks gives no date) and its bound repositories (FR-301).
/// </summary>
public sealed record PublishedOwnedApi
{
    public PublishedOwnedApi(
        ApiIdentity api, ApiOwner owner, IReadOnlyList<string> labels, PublishedApiProtocol protocol, DateTimeOffset? importedAt, IReadOnlyList<RepositoryName> boundRepositories)
    {
        Api = api;
        Owner = owner;
        Labels = labels;
        Protocol = protocol;
        ImportedAt = importedAt;
        BoundRepositories = boundRepositories;
    }

    public ApiIdentity Api { get; }

    public ApiOwner Owner { get; }

    public IReadOnlyList<string> Labels { get; }

    public PublishedApiProtocol Protocol { get; }

    public DateTimeOffset? ImportedAt { get; }

    public IReadOnlyList<RepositoryName> BoundRepositories { get; }

    /// <summary>The files Microcks imports it from in its bound repositories, those of the active importers first (EP-007).</summary>
    public IReadOnlyList<PublishedContractFile> ContractFiles { get; init; } = [];

    /// <summary>Every repository its importers read, bound or not: what tells its owner again once one is attached or detached (A2.8).</summary>
    public IReadOnlyList<RepositoryName> ReadRepositories { get; init; } = [];

    /// <summary>The repositories its importers lost their link to (A2.8).</summary>
    public IReadOnlyList<RepositoryName> UnlinkedRepositories { get; init; } = [];
}
