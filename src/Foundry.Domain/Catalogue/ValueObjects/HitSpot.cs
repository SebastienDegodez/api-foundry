namespace Foundry.Domain.Catalogue;

/// <summary>
/// Where in an API a search of the catalogue found a name (FR-106): the API itself (neither), one of its operations, as its
/// page names it, or a field of the request of one of them.
/// </summary>
public sealed record HitSpot(string? Operation, string? Field)
{
    /// <summary>The API itself.</summary>
    public static HitSpot TheApi { get; } = new(null, null);

    /// <summary>The order of its kind among the results (Q2): the APIs, then the operations, then the fields.</summary>
    internal int Rank() => (Operation is null ? 0 : 1) + (Field is null ? 0 : 1);
}
