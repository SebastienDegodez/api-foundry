using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the repository holds no .NET code Foundry generated for this API (FR-505), so nothing to migrate: no lock of its
/// client, or the lock of a client in another language, which <paramref name="found"/> names.
/// </summary>
public sealed class ClientNotGeneratedException(ApiName api, LockedLanguage? found) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientNotGenerated";

    public ApiName Api { get; } = api;

    /// <summary>The folder the client was looked for in, relative to the root of the repository.</summary>
    public string Folder => ClientName.Of(Api).Folder;

    /// <summary>The language of the client found there; none when there is no client.</summary>
    public LockedLanguage? Found { get; } = found;
}
