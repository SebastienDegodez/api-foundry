using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API as the « Portail partenaires » shows it (FR-601, principle 7): its name, its version and the date it was verified,
/// nothing else: no owner team, no traffic, no internal name.
/// </summary>
public sealed record PartnerApiViewModel(string Name, string Version, DateTimeOffset VerifiedAt)
{
    public static PartnerApiViewModel Of(PartnerApi api) => new(api.Api.Name.Value, api.Api.Version.Value, api.VerifiedAt);
}
