using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Cli;

/// <summary>The access secret of the person to the recette of an API, read from its environment variable (<see cref="RecetteSecretVariable"/>, FR-502, NFR-04).</summary>
internal static class RecetteSecrets
{
    /// <summary>The secret; refused with <see cref="UsageRefusedException"/>, which names the variable and never repeats it, when there is none that can be sent.</summary>
    public static RecetteSecret Read(CliEnvironment environment, ApiName api)
    {
        var variable = RecetteSecretVariable.Of(api).Name;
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
