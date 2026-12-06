namespace Foundry.Domain.Design;

/// <summary>The bodies of an observed call, each read member by member (E2.16).</summary>
internal sealed record ObservedBodies(ObservedDocument Request, ObservedDocument Response);
