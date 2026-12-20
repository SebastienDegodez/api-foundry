using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the visibility of an API is chosen by its owner team alone (A5.2): the caller belongs to none of its teams, or the
/// API has none (without owner, or not in the catalogue).
/// </summary>
public sealed class VisibilityReservedToOwnerTeamException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "VisibilityReservedToOwnerTeam";

    public ApiName Api { get; } = api;
}
