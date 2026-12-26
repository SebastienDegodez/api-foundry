namespace Foundry.Application.Catalogue;

/// <summary>
/// The page of an API at the « Portail partenaires » (FR-601, FR-607): its name, its version, the date it was verified, and
/// the operations of the open part of its contract, each with the address of its page; nothing of a team.
/// </summary>
public sealed record PartnerApiPageViewModel(string Name, string Version, DateTimeOffset VerifiedAt, IReadOnlyList<OperationSummaryViewModel> Operations)
{
    /// <summary>What the contract says of the API, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>The licence its contract gives it; none when it gives none, or when it may not be read (EP-006-S10).</summary>
    public CatalogueLicense? License { get; init; }
}
