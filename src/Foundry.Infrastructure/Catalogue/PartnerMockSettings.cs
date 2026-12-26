using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The address the partner companies reach Microcks at (<c>foundry.microcks.partners-url</c>, EP-006-S10 AC-03), which may not be
/// the one the people of the platform do; without it, the one their browsers do (<c>foundry.microcks.console-url</c>). Never
/// <c>foundry.microcks.url</c>: only Foundry calls it, and the name of an internal host would leave with the code generated.
/// </summary>
internal static class PartnerMockSettings
{
    internal const string Address = "foundry.microcks.partners-url";
    private const string Browsers = "foundry.microcks.console-url";

    /// <summary>
    /// The address of the mocks a partner calls; none when Foundry knows none to give. An address written for them that is no http nor https one,
    /// or that holds a user, a query or a fragment, stops the start (<see cref="InvalidOperationException"/>): it would be
    /// written in the code of every partner. The address of the browsers, which serves the portal too, is only not given then.
    /// </summary>
    internal static Uri? AddressOf(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, Address)?.Trim() is not { Length: > 0 } written)
        {
            return Given(FoundrySettings.Text(configuration, Browsers)?.Trim());
        }

        // The value is not repeated: it may hold a password.
        return Given(written) ?? throw new InvalidOperationException($"{Address} must be an http or https address without user, query nor fragment");
    }

    private static Uri? Given(string? written) => MockAddress.Served(written) is { } address ? new Uri(address.Value) : null;
}
