using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The file Foundry hands the contract served to Kiota in, named with the client and the version of the API
/// (<c>AcmePayments-2.3.0.openapi.yaml</c>), beside the folders of the clients, <c>src/Generated/</c> (FR-405, EP-004-S04).
/// Kiota writes its place in the lock relative to the folder of the client, <c>../AcmePayments-2.3.0.openapi.yaml</c>, the
/// same on every machine: the lock thus names the version of the contract, which Foundry reads back to ask the catalogue
/// for it again. Foundry removes the file once Kiota has run. The name of the client has only letters and digits; a version
/// holding a separator of paths would leave <c>src/Generated/</c>: it names no file (<see cref="ContractVersionUnnamableException"/>)
/// and no place of a lock names it.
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
        Name = client.Value + "-" + version.Value + Extension;
    }

    /// <summary>The name of the file: <c>AcmePayments-2.3.0.openapi.yaml</c>.</summary>
    public string Name { get; }

    /// <summary>Its place relative to the root of the repository: <c>src/Generated/AcmePayments-2.3.0.openapi.yaml</c>.</summary>
    public string RepositoryPath => ClientName.GeneratedFolder + "/" + Name;

    /// <summary>
    /// The version the place a lock gives names, read back from <c>../AcmePayments-2.3.0.openapi.yaml</c>; none when the
    /// place is not one of a contract of that client Foundry handed to Kiota.
    /// </summary>
    public static ApiVersion? VersionIn(ClientName client, ContractPlace place)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(place);
        var location = place.Value;
        var prefix = FromClientFolder + client.Value + "-";
        var named = location.StartsWith(prefix, StringComparison.Ordinal) && location.EndsWith(Extension, StringComparison.Ordinal)
            && location.Length > prefix.Length + Extension.Length;
        var version = named ? location[prefix.Length..^Extension.Length] : null;
        return version is not null && NamesAFile(version) ? new ApiVersion(version) : null;
    }

    /// <summary>Whether a version names a file of <c>src/Generated/</c>: it holds no separator of paths.</summary>
    private static bool NamesAFile(string version) => version.IndexOfAny(['/', '\\']) < 0;
}
