using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the date until which a version of the API stays served is fixed and moved by its owner team alone (FR-305): the
/// caller belongs to none of its teams, or the API has none (common, or of an unknown owner).
/// </summary>
public sealed class ServiceEndReservedToOwnerTeamException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ServiceEndReservedToOwnerTeam";

    public ApiName Api { get; } = api;
}
