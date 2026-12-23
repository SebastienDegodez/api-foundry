using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Cli;

/// <summary>
/// The environment variable that holds the access secret of the person to the recette of an API (FR-502, NFR-04):
/// <c>FOUNDRY_RECETTE_SECRET_</c>, then the name of the API in capitals, <c>_</c> for all but its letters and digits. One per API,
/// so that the address one team declares never receives the secret of the API of another.
/// </summary>
internal static class RecetteSecretVariable
{
    private const string Prefix = "FOUNDRY_RECETTE_SECRET_";

    public static string Of(ApiName api) =>
        Prefix + string.Concat(api.Value.Select(character => char.IsAsciiLetterOrDigit(character) ? char.ToUpperInvariant(character) : '_'));

    /// <summary>The secret; refused with <see cref="UsageRefusedException"/>, which names the variable and never repeats it, when there is none that can be sent.</summary>
    public static RecetteSecret Read(CliEnvironment environment, ApiName api)
    {
        var variable = Of(api);
        if (environment.Value(null, variable) is not { Length: > 0 } written)
        {
            throw new UsageRefusedException("call.recetteSecretMissing", variable, api.Value);
        }

        try
        {
            return RecetteSecret.Of(written);
        }
        catch (RecetteSecretRefusedException refused)
        {
            throw refused.Flaw == RecetteSecretFlaw.TooShort
                ? new UsageRefusedException("call.recetteSecretTooShort", variable, RecetteSecret.Shortest)
                : new UsageRefusedException("call.recetteSecretNotSendable", variable);
        }
    }
}
