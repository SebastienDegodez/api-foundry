namespace Foundry.Domain.Access;

/// <summary>The right given on an API until now and the one given from now on; none before one is given, or once it is withdrawn.</summary>
public sealed record ApiRightReplacement(ApiRight? From, ApiRight? To);
