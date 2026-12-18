using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the replay of each version a pull request proposes, prepared at a pass of the projection (FR-302): the verified
/// examples of the version in force written as examples of the new version in a replay pull request, then whether Microcks
/// holds them for the new version.
/// </summary>
public sealed record PrepareVersionReplaysCommand(PassId PassId);
