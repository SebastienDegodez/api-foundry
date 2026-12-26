using Foundry.Application.Design;
using System.Text.RegularExpressions;
using Foundry.Application.ImportedApis;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Cli;

/// <summary>Where <c>--contract</c> reads the input contract (E1.1): one implementation per scheme, so a new source is one more class.</summary>
internal interface IContractSource
{
    ValueTask<ContractDocument> ReadAsync(CancellationToken cancellationToken);
}

/// <summary>A contract file on disk, named after its file name.</summary>
internal sealed class FileContractSource(string workingDirectory, string file) : IContractSource
{
    public ValueTask<ContractDocument> ReadAsync(CancellationToken cancellationToken) => new(ContractAuditsModule.ReadContractAsync(workingDirectory, file, cancellationToken));
}

/// <summary>The contract of an API Microcks already imported, read with the same query as the web page (<c>microcks:&lt;API name&gt;:&lt;version&gt;</c>).</summary>
internal sealed class MicrocksContractSource(ApiIdentity api, RetrieveImportedContractUseCase retrieve) : IContractSource
{
    public ValueTask<ContractDocument> ReadAsync(CancellationToken cancellationToken) => retrieve.RetrieveAsync(api, cancellationToken);
}

/// <summary>
/// Reads the value of <c>--contract</c>: <c>microcks:&lt;API name&gt;:&lt;version&gt;</c> for an API imported in Microcks,
/// any other <c>&lt;scheme&gt;:</c> refused as not supported (a repository source, <c>git:</c>, comes with its connector),
/// a file path otherwise (a one-letter drive such as <c>C:</c> is a path).
/// </summary>
internal static partial class ContractSources
{
    private const string Microcks = "microcks";

    public static IContractSource Of(string value, string workingDirectory, Func<RetrieveImportedContractUseCase> microcks)
    {
        var scheme = Scheme().Match(value);
        if (!scheme.Success)
        {
            return new FileContractSource(workingDirectory, value);
        }
        if (scheme.Groups[1].Value != Microcks)
        {
            throw new UsageRefusedException("usage.source-not-supported", scheme.Groups[1].Value);
        }
        var api = Api(scheme.Groups[2].Value);
        return new MicrocksContractSource(api, microcks());
    }

    /// <summary>The contract file this value names, for a command that reads no other source; any <c>&lt;scheme&gt;:</c> is refused.</summary>
    public static IContractSource FileOf(string value, string workingDirectory) =>
        Scheme().Match(value) is { Success: true } scheme
            ? throw new UsageRefusedException("usage.client-contract-file", scheme.Groups[1].Value)
            : new FileContractSource(workingDirectory, value);

    private static ApiIdentity Api(string nameAndVersion)
    {
        var separator = nameAndVersion.LastIndexOf(':');
        return separator < 1 || separator == nameAndVersion.Length - 1
            ? throw new UsageRefusedException("usage.microcks-api", nameAndVersion)
            : ApiIdentity.Of(nameAndVersion[..separator], nameAndVersion[(separator + 1)..]);
    }

    [GeneratedRegex(@"\A([a-zA-Z][a-zA-Z0-9+.\-]+):(.*)\z", RegexOptions.Singleline)]
    private static partial Regex Scheme();
}
