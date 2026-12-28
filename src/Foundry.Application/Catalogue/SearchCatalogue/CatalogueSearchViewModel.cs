using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a search of the catalogue found (FR-106, Q2): the results shown, the APIs first, then the skills of their agents, the operations and the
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
/// the API was observed. Its protocol and its import date complete the four facts read of an API no team owns (A4.2).
/// </summary>
public sealed record CatalogueSearchResultViewModel(CatalogueSearchResultKind Kind, ApiIdentity Api, ApiOwner Owner, string? Operation, string? Field)
{
    public required string Protocol { get; init; }

    /// <summary>When Microcks imported the API; none when it gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }

    /// <summary>What the agent that serves the API can do, as its card names it; none for another kind of result.</summary>
    public string? Skill { get; init; }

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
    Skill,
}
