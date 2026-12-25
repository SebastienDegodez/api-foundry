using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>The instant of the last decision that changes the mock of an API for a company: its opening, or a mask, which is for every company.</summary>
internal static class PartnerMockDecisions
{
    internal static DateTimeOffset LastAbout(PartnerOpening opening, PartnerDecisions decisions, PartnerMaskDecisions masks) =>
        masks.About(opening.Api).Select(mask => mask.Trace.At).Append(decisions.LastAbout(opening)?.Trace.At ?? DateTimeOffset.MinValue).Max();
}
