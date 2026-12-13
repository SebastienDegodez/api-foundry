using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A REST contract read, with the team spaces that own it (API ownership rule, §11 Isolation).</summary>
public sealed record OwnedContract(ApiOwner Owner, RestContract Contract);
