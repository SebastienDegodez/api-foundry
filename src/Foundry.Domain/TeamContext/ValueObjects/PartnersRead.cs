using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The partner companies, by slug, a person read an API is open to, and confirmed (A4.3): one it was opened to since is not among
/// them, so the confirmation is asked again.
/// </summary>
public sealed record PartnersRead(IReadOnlyCollection<string> Companies)
{
    /// <summary>Nothing read, nothing confirmed.</summary>
    public static PartnersRead None { get; } = new([]);

    /// <summary>
    /// Refuses, with <see cref="ApiOpenToPartnersException"/> which names them all, as long as one company this API is open to was
    /// not read.
    /// </summary>
    internal void RequireAll(ApiName api, IReadOnlyList<NamedPartner> partners)
    {
        if (partners.Any(partner => !Companies.Contains(partner.Company.Value)))
        {
            throw new ApiOpenToPartnersException(api, partners);
        }
    }
}
