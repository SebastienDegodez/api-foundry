using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the instance is older than the command line and does not say how a contract gives access (FR-502): nothing is sent until it is updated.</summary>
public sealed class RecetteAccessNotServedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecetteAccessNotServed";

    public ApiName Api { get; } = api;
}
