using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The counts of one API in one hour (FR-102, FR-103).</summary>
public sealed record ApiSlice(ApiIdentity Api, CountSlice Slice);
