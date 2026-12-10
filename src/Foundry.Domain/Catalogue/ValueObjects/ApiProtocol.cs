namespace Foundry.Domain.Catalogue;

/// <summary>How an API of the catalogue is served: REST only in the catalogue of P1 (FR-101).</summary>
public sealed record ApiProtocol(string Name)
{
    public static ApiProtocol Rest { get; } = new("REST");

    /// <summary>The protocols the catalogue knows, those its protocol filter offers: REST alone in P1.</summary>
    public static IReadOnlyList<ApiProtocol> Known { get; } = [Rest];
}
