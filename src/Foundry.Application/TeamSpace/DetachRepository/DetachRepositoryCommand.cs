using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: an administrator of the instance detaches from a team space a repository attached to it (A2.8).</summary>
public sealed record DetachRepositoryCommand(RepositoryDecisionId Id, TypedRepository Typed, string Person);
