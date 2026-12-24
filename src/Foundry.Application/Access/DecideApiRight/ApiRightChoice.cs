using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The right chosen for a group or a person on an API; none to withdraw the one they were given.</summary>
public sealed record ApiRightChoice(HeldApi On, ApiRight? Right);
