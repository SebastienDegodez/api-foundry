namespace Foundry.Application.Catalogue;

/// <summary>
/// The page of an operation at the « Portail partenaires » (FR-607, FR-104, principle 7), as the view of the company holds
/// it: the API (its name, its version, the date it was verified), the operation (how the page names it, its key, its group,
/// what the contract says of it), the fields of its request with their type and rules, and its verified examples. Nothing
/// else: no owner team, no repository, no traffic, no divergence, no audit, no reviewer, no provenance.
/// </summary>
public sealed record PartnerOperationViewModel(
    string Api,
    string Version,
    DateTimeOffset VerifiedAt,
    string Operation,
    string Key,
    string? Group,
    IReadOnlyList<CatalogueField> Fields,
    IReadOnlyList<PartnerExampleViewModel> Examples)
{
    /// <summary>What the contract says of the operation, as written; none when it says nothing.</summary>
    public string? Description { get; init; }
}

/// <summary>
/// A verified example as a partner reads it (FR-104, FR-607): its name, whether it is nominal or an error (<c>nominal</c>,
/// <c>error</c>) and the status of its response when known, its technique, and the day the owner team last reviewed it,
/// never who.
/// </summary>
public sealed record PartnerExampleViewModel(string Example, string Kind, string? Status, string Technique, DateTimeOffset? ReviewedAt);
