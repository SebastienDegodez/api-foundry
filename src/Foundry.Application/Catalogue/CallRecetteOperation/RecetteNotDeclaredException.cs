using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the owner team of the API declared no recette address in the catalogue (FR-502): no address is asked of the person who calls, so nothing is sent.</summary>
public sealed class RecetteNotDeclaredException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecetteNotDeclared";

    public ApiName Api { get; } = api;
}
