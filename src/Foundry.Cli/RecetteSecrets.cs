using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Cli;

/// <summary>The access secret of the person to the recette of an API, read from its environment variable (<see cref="RecetteSecretVariable"/>, FR-502, NFR-04).</summary>
internal static class RecetteSecrets
{
    /// <summary>What the person put in the variable of this API, unread: a call refused for another reason first does not ask for it.</summary>
    public static OfferedSecret Offered(CliEnvironment environment, ApiName api) => new(environment.Value(null, RecetteSecretVariable.Of(api).Name));

    /// <summary>The refusal of a secret, which names the variable and never repeats what it holds.</summary>
    public static UsageRefusedException Refused(RecetteSecretFlaw flaw, ApiName api)
    {
        var variable = RecetteSecretVariable.Of(api).Name;
        return flaw switch
        {
            RecetteSecretFlaw.Missing => new UsageRefusedException("call.recetteSecretMissing", variable, api.Value),
            RecetteSecretFlaw.TooShort => new UsageRefusedException("call.recetteSecretTooShort", variable, RecetteSecret.Shortest),
            _ => new UsageRefusedException("call.recetteSecretNotSendable", variable),
        };
    }
}
