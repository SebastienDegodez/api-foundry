using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Which example: the API, in its version, and the item's key, its operation and its name.</summary>
public sealed record ExampleSubject(ApiIdentity Api, ReviewItemKey Key);
