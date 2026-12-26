using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An API of the internal view of the catalogue, as a person discovers it from the command line (FR-501): who owns it, and how it is served.</summary>
public sealed record CataloguedApi(ApiOwner Owner, ApiProtocol Protocol)
{
    /// <summary>Whether the catalogue shows its detail, its divergences included: only for an API a team owns (A4.2).</summary>
    public bool ShowsItsDetail() => Owner.Teams.Count > 0;

    /// <summary>
    /// Refuses to list the operations of an API no command calls: with <see cref="ApiWithoutOwnerException"/> when no team owns
    /// it, with <see cref="ProtocolNotCallableException"/> when it is not a REST API.
    /// </summary>
    public void RequireCallable(ApiName api)
    {
        if (!ShowsItsDetail())
        {
            throw new ApiWithoutOwnerException(api, Owner.Knowledge);
        }
        if (Protocol != ApiProtocol.Rest)
        {
            throw new ProtocolNotCallableException(api, Protocol);
        }
    }
}
