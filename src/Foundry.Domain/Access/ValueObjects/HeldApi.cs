using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>A group or a person, and the one API, every version included, they are given a right on.</summary>
public sealed record HeldApi(RoleHolder Holder, ApiName Api);
