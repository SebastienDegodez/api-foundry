using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>The claims that wait for an administrator of the instance, the oldest first (A4.5).</summary>
public sealed record ApiClaimsViewModel(IReadOnlyList<WaitingApiClaimViewModel> Claims);

/// <summary>
/// One claim: the API, the team space that wants it, who asked and when, and the partner companies the API is open to, who read it again once
/// it is validated.
/// </summary>
public sealed record WaitingApiClaimViewModel(Guid Id, string Api, string Space, string Person, DateTimeOffset At, IReadOnlyList<ApiPartnerViewModel> Partners)
{
    internal static WaitingApiClaimViewModel Of(ApiClaimEntry claimed, IReadOnlyList<NamedPartner> partners)
    {
        var ((_, (id, (api, space))), (trace, _)) = claimed;
        return new(id.Value, api.Value, space.Value, trace.Person, trace.At, [.. partners.Select(partner => new ApiPartnerViewModel(partner.Company.Value, partner.Name))]);
    }
}
