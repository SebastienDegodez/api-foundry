using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: Foundry does not read SDK repositories on this forge: the instance has no access to it, or the forge is not
/// served for SDK repositories yet (EP-007).
/// </summary>
public sealed class SdkRepositoryForgeNotServedException(Forge forge, string edition = "") : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryForgeNotServed";

    public Forge Forge { get; } = forge;

    /// <summary>What a person knows the forge by, with its edition when that one alone is not served: <c>Azure DevOps Server</c>.</summary>
    public string Named { get; } = forge.DisplayName + edition;
}
