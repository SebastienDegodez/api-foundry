using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Command: an administrator of the instance detaches from a team space a repository attached to it (A2.8); <paramref name="Read"/>, the
/// partner accesses they read it ends and confirmed (A4.2), none the first time.
/// </summary>
public sealed record DetachRepositoryCommand(RepositoryDecisionId Id, TypedRepository Typed, LossesRead Read, string Person);
