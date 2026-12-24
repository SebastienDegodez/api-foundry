using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the recette address of an API is declared, changed and withdrawn by its owner team alone (FR-502): the caller
/// may change the team space of none of its teams (a reader changes nothing, A2.2), or the API has none (without owner, or not in the catalogue).
/// </summary>
public sealed class RecetteReservedToOwnerTeamException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecetteReservedToOwnerTeam";

    public ApiName Api { get; } = api;
}
