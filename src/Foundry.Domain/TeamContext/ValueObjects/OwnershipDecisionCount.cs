namespace Foundry.Domain.TeamContext;

/// <summary>
/// How many decisions the journals that give the APIs their owners held at some moment: those on the assignments and those on the
/// repositories. Neither is ever rewritten, so that what came after is told without comparing clocks.
/// </summary>
public sealed record OwnershipDecisionCount(int Assignments, int Repositories);
