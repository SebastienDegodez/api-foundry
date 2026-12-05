namespace Foundry.Domain.Design;

/// <summary>
/// Whether the example a step of an existing Arazzo is given was already held by the contract or designed by Foundry
/// for the request (E3.8).
/// </summary>
public enum ExampleReuse
{
    /// <summary>A named example of the contract: nothing new is proposed.</summary>
    Reused,

    /// <summary>A new example, proposed for review.</summary>
    Designed,
}

/// <summary>What an <see cref="ExampleReuse"/> is written as.</summary>
public static class ExampleReuseExtensions
{
    public static string Code(this ExampleReuse reuse) => reuse.ToString().ToLowerInvariant();
}
