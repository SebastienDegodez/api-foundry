using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: other APIs of the catalogue read their secret from the variable of this one (NFR-04): the recette of one could receive the secret of another, so nothing is sent.</summary>
public sealed class RecetteSecretSharedException(ApiName api, ValueList<ApiName> others) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecetteSecretShared";

    public ApiName Api { get; } = api;

    /// <summary>The other APIs of that variable.</summary>
    public ValueList<ApiName> Others { get; } = others;

    /// <summary>The variable they share.</summary>
    public RecetteSecretVariable Variable => RecetteSecretVariable.Of(Api);
}
