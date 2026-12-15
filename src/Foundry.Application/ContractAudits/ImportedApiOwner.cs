using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>An API imported into Microcks and the owner the audits read for it (API ownership rule, §11 Isolation).</summary>
public sealed record ImportedApiOwner(ApiIdentity Api, ApiOwner Owner);
