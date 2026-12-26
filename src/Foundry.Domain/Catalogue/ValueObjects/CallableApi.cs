using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An API of the internal view of the catalogue, as the command line may call it (FR-501, FR-502): every API a team owns,
/// whatever the teams of the person, on its mock or on the recette its team declared. An API without owner is known without its detail, its mock
/// included (A4.2): it is not called.
/// </summary>
public sealed record CallableApi(ApiOwner Owner, MockAddress? Mock)
{
    /// <summary>The mock of the API, none when Foundry knows none; refused with <see cref="ApiWithoutOwnerException"/> when no team owns it.</summary>
    public MockAddress? MockOf(ApiName api)
    {
        RequireOwner(api);
        return Mock;
    }

    /// <summary>Refuses with <see cref="ApiWithoutOwnerException"/> an API no team owns: no one declares its recette either.</summary>
    public void RequireOwner(ApiName api)
    {
        if (Owner.Teams.Count == 0)
        {
            throw new ApiWithoutOwnerException(api, Owner.Knowledge);
        }
    }
}
