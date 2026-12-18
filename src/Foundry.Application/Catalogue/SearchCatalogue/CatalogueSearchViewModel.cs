using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a search of the catalogue found (FR-106, Q2): the results shown, the APIs first, then the operations, then the
/// fields, each kind the exact names first then in alphabetical order, 50 at most; and how many results it found in all.
/// </summary>
public sealed record CatalogueSearchViewModel(IReadOnlyList<CatalogueSearchResultViewModel> Results, int Total)
{
    /// <summary>Nothing found: the same answer for a term no name holds and for a term only a team keeps (NFR-02).</summary>
    public static CatalogueSearchViewModel None { get; } = new([], 0);
}

/// <summary>
/// One result: what it is, the API it belongs to with its owner, and for an operation or a field the operation (as its page
/// names it), for a field its name; the result leads to the page of its API, or of its operation. It carries the contract /
/// traffic divergences of its API as the last pass kept them, a dated fact (FR-102, EP-002-S03); none when no traffic of
/// the API was observed.
/// </summary>
public sealed record CatalogueSearchResultViewModel(CatalogueSearchResultKind Kind, ApiIdentity Api, ApiOwner Owner, string? Operation, string? Field)
{
    public CatalogueSearchDivergencesViewModel? Divergences { get; init; }
}

/// <summary>
/// The contract / traffic divergences of the API of a result (FR-102): how many break, how many do not, how many were
/// accepted, and when they were checked. A dated fact, never a verdict.
/// </summary>
public sealed record CatalogueSearchDivergencesViewModel(int Breaking, int NonBreaking, int Accepted, DateTimeOffset CheckedAt);

/// <summary>What a result of a search of the catalogue is.</summary>
public enum CatalogueSearchResultKind
{
    Api,
    Operation,
    Field,
}
