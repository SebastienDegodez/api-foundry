using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The date until which a version of an API stays served, as its owner team announces it (FR-305): « v2.4.1 servie jusqu'au 2027-06-30 ».</summary>
public sealed record ServiceEnd(ApiVersion Version, DateOnly Until);
