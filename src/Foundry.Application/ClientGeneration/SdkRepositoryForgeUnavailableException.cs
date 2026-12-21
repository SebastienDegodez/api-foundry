using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>The forge of an SDK repository did not answer, or answered a failure: nothing is recorded, the gift may be made again (EP-007).</summary>
public sealed class SdkRepositoryForgeUnavailableException(Forge forge, Exception? cause = null) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryForgeUnavailable";

    public Forge Forge { get; } = forge;
}
