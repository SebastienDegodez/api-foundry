using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Refusal: the contract declares no access for the operation, or none the command line can give (FR-502): it cannot tell how to
/// send the secret of the person, so nothing is sent.
/// </summary>
public sealed class RecetteAccessUnsupportedException(ApiName api, ValueList<string> declared) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecetteAccessUnsupported";

    public ApiName Api { get; } = api;

    /// <summary>The accesses the contract declares, as <see cref="DeclaredAccesses"/> reads them; none when it declares none.</summary>
    public ValueList<string> Declared { get; } = declared;
}
