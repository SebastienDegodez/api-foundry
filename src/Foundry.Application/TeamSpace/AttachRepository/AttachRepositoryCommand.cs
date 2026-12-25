using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Command: an administrator of the instance attaches a repository to a team space (A2.8); <paramref name="Confirmed"/>, the other
/// spaces they read it belongs to and confirmed, none the first time.
/// </summary>
public sealed record AttachRepositoryCommand(RepositoryDecisionId Id, TypedRepository Typed, ConfirmedSpaces Confirmed, string Person);
