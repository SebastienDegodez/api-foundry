using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the repository holds no .NET code Foundry generated for this API (FR-505), so nothing to migrate: no lock of its
/// client, or a client in another language, which <paramref name="found"/> names: in the folder of the .NET client, or in the one
/// of its own language.
/// </summary>
public sealed class ClientNotGeneratedException(ClientName client, LockedLanguage? found) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientNotGenerated";

    /// <summary>The .NET client of this API was looked for in its folder, where one in <paramref name="found"/> may be.</summary>
    public ClientNotGeneratedException(ApiName api, LockedLanguage? found) : this(ClientName.Of(api), found)
    {
    }

    public ApiName Api => client.Api;

    /// <summary>The folder of the client found, else the one the .NET client was looked for in, relative to the root of the repository.</summary>
    public string Folder => client.Folder;

    /// <summary>The language of the client found there; none when there is no client.</summary>
    public LockedLanguage? Found { get; } = found;

    /// <summary>Whether the client found has a folder of its own, which the generation of the .NET one leaves as it is.</summary>
    public bool FoundApart => client.Language != ClientLanguage.CSharp;
}
