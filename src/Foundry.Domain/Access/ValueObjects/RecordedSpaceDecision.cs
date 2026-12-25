namespace Foundry.Domain.Access;

/// <summary>
/// A decision as the journal tells it: with the name the space had until then, none when it had none. The name comes from the
/// decision recorded before, so that two administrators who rename a space at once are both told truly.
/// </summary>
public sealed record RecordedSpaceDecision(SpaceDecision Decision, SpaceName? Replaced);
