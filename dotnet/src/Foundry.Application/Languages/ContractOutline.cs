using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>What a generation reads of a contract: which API, and its operations.</summary>
public sealed record ContractOutline(ApiIdentity Api, IReadOnlyList<OperationKey> Operations);
