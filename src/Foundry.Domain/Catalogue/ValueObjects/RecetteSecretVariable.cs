using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The environment variable that holds the access secret of a person to the recette of an API (FR-502, NFR-04):
/// <c>FOUNDRY_RECETTE_SECRET_</c>, then the name of the API in capitals, <c>_</c> for all but its letters and digits. Names that
/// differ by a capital, an accent or a punctuation mark alone lead to one variable (<c>acme-payments</c>, <c>acme.payments</c>):
/// <see cref="Require"/> refuses them, so that the recette of one never receives the secret of the other.
/// </summary>
public sealed record RecetteSecretVariable
{
    private const string Prefix = "FOUNDRY_RECETTE_SECRET_";

    private RecetteSecretVariable(string name)
    {
        Name = name;
    }

    /// <summary>The name of the variable.</summary>
    public string Name { get; }

    /// <summary>The variable of the secret of this API.</summary>
    public static RecetteSecretVariable Of(ApiName api) =>
        new(Prefix + string.Concat(api.Value.Select(character => char.IsAsciiLetterOrDigit(character) ? char.ToUpperInvariant(character) : '_')));

    /// <summary>Refuses with <see cref="RecetteSecretSharedException"/> the API whose variable is that of another API of this catalogue.</summary>
    public static void Require(ApiName api, IEnumerable<ApiName> catalogue)
    {
        var variable = Of(api);
        ValueList<ApiName> others = [.. catalogue.Where(other => other != api && Of(other) == variable)];
        if (others.Count > 0)
        {
            throw new RecetteSecretSharedException(api, others);
        }
    }
}
