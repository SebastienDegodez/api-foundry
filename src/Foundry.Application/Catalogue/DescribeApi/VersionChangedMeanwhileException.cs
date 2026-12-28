using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: another version of the API came into force while its operations were read one by one (P5.4); described together, they would be of no version.</summary>
public sealed class VersionChangedMeanwhileException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "VersionChangedMeanwhile";

    public ApiName Api { get; } = api;
}
