using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An API of the internal view of the catalogue, as the command line may call it (FR-501, FR-502): every API a team owns,
/// whatever the teams of the person, on its mock and nowhere else. An API without owner is known without its detail, its mock
/// included (A4.2): it is not called.
/// </summary>
public sealed record CallableApi(ApiOwner Owner, MockAddress? Mock)
{
    /// <summary>The mock of the API, none when Foundry knows none; refused with <see cref="ApiWithoutOwnerException"/> when no team owns it.</summary>
    public MockAddress? MockOf(ApiName api) => Owner.Teams.Count == 0 ? throw new ApiWithoutOwnerException(api) : Mock;
}
