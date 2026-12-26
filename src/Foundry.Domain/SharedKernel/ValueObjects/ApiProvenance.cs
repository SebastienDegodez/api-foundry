namespace Foundry.Domain.SharedKernel;

/// <summary>
/// An API with a contract the catalogue holds, as far as who owns it goes: its owner now, and the repositories its importers read, whose
/// teams tell that owner when no assignment does (A2.8). Shared kernel.
/// </summary>
public sealed record ApiProvenance(ApiOwnership Held, ValueList<RepositoryName> Repositories)
{
    /// <summary>The API, in the version the catalogue holds.</summary>
    public ApiIdentity Api => Held.Api;

    /// <summary>Its owner now.</summary>
    public ApiOwner Owner => Held.Owner;
}
