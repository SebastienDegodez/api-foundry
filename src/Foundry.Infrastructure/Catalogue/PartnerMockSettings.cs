using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The address the partner companies reach Microcks at (<c>foundry.microcks.partners-url</c>, EP-006-S10 AC-03), which may not be
/// the one the people of the company do; without it, the one the portal shows.
/// </summary>
internal static class PartnerMockSettings
{
    internal const string Address = "foundry.microcks.partners-url";

    /// <summary>
    /// The address of the mocks a partner calls; none when Foundry knows none. An address written that is no http nor https one,
    /// or that holds a user, a query or a fragment, stops the start (<see cref="InvalidOperationException"/>): it would be
    /// written in the code of every partner.
    /// </summary>
    internal static Uri? AddressOf(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, Address)?.Trim() is not { Length: > 0 } written)
        {
            return CatalogueModule.MocksOf(configuration);
        }

        // The value is not repeated: it may hold a password.
        return MockAddress.Served(written) is { } address
            ? new Uri(address.Value)
            : throw new InvalidOperationException($"{Address} must be an http or https address without user, query nor fragment");
    }
}
