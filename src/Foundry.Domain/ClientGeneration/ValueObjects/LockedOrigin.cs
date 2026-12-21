namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Where the code a lock of Kiota fixes comes from (FR-405, EP-004-S04): the place of its contract, which names its version,
/// and the version of Kiota that wrote it; none when the lock does not say.
/// </summary>
public sealed record LockedOrigin(ContractPlace Contract, GeneratorVersion? Generator);
