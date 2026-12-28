using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>Foundry holds SDK repositories in this language, but not on this forge yet (EP-007): it has no pipeline to give them there.</summary>
public sealed class SdkLanguageNotOnForgeException(ClientLanguage language, Forge forge) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkLanguageNotOnForge";

    public ClientLanguage Language { get; } = language;

    public Forge Forge { get; } = forge;
}
