using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>Command: a pass of the catalogue looks for the versions now in force the SDK repositories are to follow (EP-007).</summary>
public sealed record FollowSdkContractsCommand(PassId Pass);
