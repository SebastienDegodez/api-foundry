namespace Foundry.Domain.SharedKernel;

/// <summary>An API and who owns it now. Shared kernel.</summary>
public sealed record ApiOwnership(ApiIdentity Api, ApiOwner Owner);
