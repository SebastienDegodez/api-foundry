using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the instance does not say which responses the contract of the API declares (FR-503), as its catalogue was kept
/// before it read them: no answer could be told declared or not, so nothing is sent. The next pass of the catalogue reads them.
/// </summary>
public sealed class DeclaredResponsesUnknownException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "DeclaredResponsesUnknown";

    public ApiName Api { get; } = api;
}
