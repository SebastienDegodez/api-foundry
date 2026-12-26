using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The partner companies an API is open to at this very moment, and what the person read of them and confirmed (A4.3).</summary>
public sealed record ConfirmedPartners(IReadOnlyList<NamedPartner> Open, PartnersRead Read);
