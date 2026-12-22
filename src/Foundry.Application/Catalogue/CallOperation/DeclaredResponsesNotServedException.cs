using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the instance serves no declared response for any API (FR-503), as it is older than the command line: no answer could
/// be told declared or not, so nothing is sent until the instance is updated.
/// </summary>
public sealed class DeclaredResponsesNotServedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "DeclaredResponsesNotServed";

    public ApiName Api { get; } = api;
}
