namespace Foundry.Domain.SharedKernel;

/// <summary>A partner company an API is open to, and the name its people know it by (<c>Lumen Bank</c>). Shared kernel.</summary>
public sealed record NamedPartner(PartnerCompanyId Company, string Name);
