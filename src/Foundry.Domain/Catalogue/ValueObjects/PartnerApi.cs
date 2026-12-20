using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An API as the view of a partner company lists it (FR-601, principle 7): its name, its version and the date of the pass
/// that verified it, nothing else: neither its owner team, nor its traffic, nor its audit.
/// </summary>
public sealed record PartnerApi(ApiIdentity Api, DateTimeOffset VerifiedAt)
{
    /// <summary>Its name.</summary>
    public ApiName Name => Api.Name;
}
