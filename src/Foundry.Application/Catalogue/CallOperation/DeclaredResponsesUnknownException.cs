using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the instance does not say which responses the contract of the API declares (FR-503), as its catalogue was kept
/// before it read them, or as it no longer reads that contract: no answer could be told declared or not, so nothing is sent. The
/// next pass of the catalogue that reads the contract keeps them.
/// </summary>
public sealed class DeclaredResponsesUnknownException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "DeclaredResponsesUnknown";

    public ApiName Api { get; } = api;
}
