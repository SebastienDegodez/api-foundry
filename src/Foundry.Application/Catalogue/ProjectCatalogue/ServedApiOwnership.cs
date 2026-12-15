using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API Microcks serves, as the projection of the catalogue reads it (FR-101): how Microcks serves it, who owns it (API
/// ownership rule), when Microcks last imported it (none when it gives no date) and its bound repositories (FR-301).
/// </summary>
public sealed record ServedApiOwnership
{
    public ServedApiOwnership(
        ApiIdentity api, ApiOwner owner, ApiProtocol protocol, DateTimeOffset? importedAt, IReadOnlyList<RepositoryName> boundRepositories)
    {
        Api = api;
        Owner = owner;
        Protocol = protocol;
        ImportedAt = importedAt;
        BoundRepositories = [.. boundRepositories];
    }

    public ApiIdentity Api { get; }

    public ApiOwner Owner { get; }

    public ApiProtocol Protocol { get; }

    public DateTimeOffset? ImportedAt { get; }

    public IReadOnlyList<RepositoryName> BoundRepositories { get; }
}
