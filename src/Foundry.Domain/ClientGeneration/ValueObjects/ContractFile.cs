using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The file Foundry hands the contract served to Kiota in, named with the client and the version of the API
/// (<c>AcmePayments-2.3.0.openapi.yaml</c>; <c>acme-payments-2.3.0.openapi.yaml</c> in Python and in Java), beside the folders of the
/// clients of its language, <c>src/Generated/</c> (FR-405, EP-004-S04). Kiota writes its place in the lock relative to the folder
/// of the client, <c>../AcmePayments-2.3.0.openapi.yaml</c>, the same on every machine: the lock thus names the version of the
/// contract, which Foundry reads back to ask the catalogue for it again. Foundry removes the file once Kiota has run. What names
/// the client holds no separator of paths; a version holding one would leave the folder: it names no file
/// (<see cref="ContractVersionUnnamableException"/>) and no place of a lock names it.
/// </summary>
public sealed record ContractFile
{
    private const string Extension = ".openapi.yaml";

    private const string FromClientFolder = "../";

    public ContractFile(ClientName client, ApiVersion version)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(version);
        if (!NamesAFile(version.Value))
        {
            throw new ContractVersionUnnamableException(version);
        }
        Name = client.Contract + "-" + version.Value + Extension;
        RepositoryPath = client.Root + "/" + Name;
    }

    /// <summary>The name of the file: <c>AcmePayments-2.3.0.openapi.yaml</c>.</summary>
    public string Name { get; }

    /// <summary>Its place relative to the root of the repository: <c>src/Generated/AcmePayments-2.3.0.openapi.yaml</c>.</summary>
    public string RepositoryPath { get; }

    /// <summary>
    /// The version the place a lock gives names, read back from <c>../AcmePayments-2.3.0.openapi.yaml</c>; none when the
    /// place is not one of a contract of that client Foundry handed to Kiota.
    /// </summary>
    public static ApiVersion? VersionIn(ClientName client, ContractPlace place)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(place);
        var prefix = client.Contract + "-";
        var version = Named(place) is { } named && named.StartsWith(prefix, StringComparison.Ordinal) ? named[prefix.Length..] : null;
        return string.IsNullOrEmpty(version) ? null : new ApiVersion(version);
    }

    /// <summary>
    /// Whether that place is one of a contract Foundry handed to Kiota for another API whose client has the same folder:
    /// <c>../Acme%20Payments-1.0.0.openapi.yaml</c> for <c>acme-payments</c> in Python or in Java. Never in .NET, whose contracts are named by
    /// the namespace those APIs share. A place Foundry would not write, as in a lock written by hand, is of no other API.
    /// </summary>
    public static bool IsOfAnother(ClientName client, ContractPlace place)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(place);
        return NamesIn(Named(place) ?? string.Empty).Any(name => name != client.Contract && client.SharesItsFolderWith(name));
    }

    /// <summary>What may name the client in <c>acme-payments-2.3.0-rc.1</c>: all that precedes a hyphen a version follows.</summary>
    private static IEnumerable<string> NamesIn(string named) =>
        Enumerable.Range(0, named.Length)
            .Where(at => named[at] == '-' && at + 1 < named.Length && char.IsAsciiLetterOrDigit(named[at + 1]))
            .Select(at => named[..at]);

    /// <summary>The client and the version the name of a file beside the folders of the clients holds; none for any other place.</summary>
    private static string? Named(ContractPlace place)
    {
        var location = place.Value;
        var beside = location.StartsWith(FromClientFolder, StringComparison.Ordinal) && location.EndsWith(Extension, StringComparison.Ordinal)
            && location.Length > FromClientFolder.Length + Extension.Length;
        var named = beside ? location[FromClientFolder.Length..^Extension.Length] : null;
        return named is not null && NamesAFile(named) ? named : null;
    }

    /// <summary>Whether a text names a file of the folder it is written in: it holds no separator of paths.</summary>
    private static bool NamesAFile(string text) => text.IndexOfAny(['/', '\\']) < 0;
}
