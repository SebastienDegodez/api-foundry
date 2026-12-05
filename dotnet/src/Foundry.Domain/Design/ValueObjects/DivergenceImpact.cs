namespace Foundry.Domain.Design;

/// <summary>
/// Whether a divergence between a contract and its traffic breaks the contract (E2.9): a call outside what it requires
/// or allows breaks it; a call carrying what it does not declare does not.
/// </summary>
public enum DivergenceImpact
{
    Breaking,
    NonBreaking,
}

/// <summary>The written form and the order of a <see cref="DivergenceImpact"/>.</summary>
public static class DivergenceImpactExtensions
{
    /// <summary>The impact as written: <c>non-breaking</c>.</summary>
    public static string Identifier(this DivergenceImpact impact) => impact switch
    {
        DivergenceImpact.Breaking => "breaking",
        DivergenceImpact.NonBreaking => "non-breaking",
        _ => throw new ArgumentOutOfRangeException(nameof(impact), impact, null),
    };

    /// <summary>Breaking when either is.</summary>
    internal static DivergenceImpact Worst(this DivergenceImpact impact, DivergenceImpact other) =>
        other == DivergenceImpact.Breaking ? DivergenceImpact.Breaking : impact;
}
