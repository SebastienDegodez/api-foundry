using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// What an authorisation rests on (EP-007): the repository as its forge knew it, and the team space that owned the API and held the repository. It
/// is worth nothing once the space no longer has both.
/// </summary>
public sealed record PipelineGrant(ForgeRepositoryId Repository, TeamSpaceId Space);
