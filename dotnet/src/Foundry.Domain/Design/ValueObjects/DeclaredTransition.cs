namespace Foundry.Domain.Design;

/// <summary>
/// A transition a team declares in its dictionary for a state field (E3.5, §14): <c>status</c>, <c>PENDING</c> to
/// <c>CANCELLED</c>.
/// </summary>
public sealed record DeclaredTransition(string Field, StateTransition Transition);
