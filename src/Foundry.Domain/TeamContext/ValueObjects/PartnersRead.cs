using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a person read of the partner companies an API is open to, and confirmed: the slug of a company whose access follows the API
/// (A4.3), and the key of an access about to end, as <see cref="LostPartnerAccess.Keys"/> writes it (A4.2). Neither stands for the other,
/// and a company the API was opened to since is not among them, so the confirmation is asked again.
/// </summary>
public sealed record PartnersRead(IReadOnlyCollection<string> Confirmed)
{
    /// <summary>Nothing read, nothing confirmed.</summary>
    public static PartnersRead None { get; } = new([]);

    /// <summary>
    /// Refuses, with <see cref="ApiOpenToPartnersException"/> which names them all, as long as one company this API is open to was
    /// not read.
    /// </summary>
    internal void RequireAll(ApiName api, IReadOnlyList<NamedPartner> partners)
    {
        if (partners.Any(partner => !Confirmed.Contains(partner.Company.Value)))
        {
            throw new ApiOpenToPartnersException(api, partners);
        }
    }

    /// <summary>The same for an API about to have no owner: refuses with <see cref="PartnersLoseAccessException"/> until each loss was read.</summary>
    internal void RequireLosses(ApiName api, IReadOnlyList<NamedPartner> partners) =>
        new LossesRead(Confirmed).RequireAll([new LostPartnerAccess(api, partners)]);
}
