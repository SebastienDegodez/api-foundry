using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: an API is opened to a partner company, or closed again, by an administrator of its owner team alone (FR-601, Q1, A2.2): the
/// caller belongs to none of its teams, the API has none (common, or of an unknown owner), or the catalogue does not hold it.
/// </summary>
public sealed class PartnerOpeningReservedToOwnerTeamException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerOpeningReservedToOwnerTeam";

    public ApiName Api { get; } = api;
}
