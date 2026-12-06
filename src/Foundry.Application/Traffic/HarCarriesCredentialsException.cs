namespace Foundry.Application.Traffic;

/// <summary>
/// A HAR file carrying a credential its author did not mask (§11 Données, E2.17): refused whole, nothing of it kept;
/// names the headers and the query parameters to mask, never their values.
/// </summary>
public sealed class HarCarriesCredentialsException(IEnumerable<string> headers, IEnumerable<string> queryParameters) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "HarCarriesCredentials";

    public IReadOnlyList<string> Headers { get; } = [.. headers];

    public IReadOnlyList<string> QueryParameters { get; } = [.. queryParameters];
}
