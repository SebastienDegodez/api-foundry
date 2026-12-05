namespace Foundry.Domain.Design;

/// <summary>
/// Where a link a workflow chains comes from (E3.4), in the order a step tries them: the contract's <c>links</c>, the
/// team's dictionary, the <c>Location</c> header the traffic shows.
/// </summary>
public enum LinkSource
{
    Contract,
    Dictionary,
    Location,
}

/// <summary>What a <see cref="LinkSource"/> is written as.</summary>
public static class LinkSourceExtensions
{
    /// <summary>As the read model writes it: <c>location</c>.</summary>
    public static string Code(this LinkSource source) => source.ToString().ToLowerInvariant();
}
