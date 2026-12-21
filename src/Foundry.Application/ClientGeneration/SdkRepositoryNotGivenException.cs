using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: no administrator gave Foundry an SDK repository for this API in this language (EP-007).</summary>
public sealed class SdkRepositoryNotGivenException(SdkTarget target) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryNotGiven";

    public SdkTarget Target { get; } = target;
}
