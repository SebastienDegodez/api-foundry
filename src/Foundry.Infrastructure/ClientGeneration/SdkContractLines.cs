using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The JSON line of one contract Foundry imported for an SDK repository (EP-007), the same in the file of the instance and in its
/// database: its identifier, the API, the language, the version, where its text is in git, the identifier of the SDK repository
/// on its forge, and the instant. A line that cannot be read is skipped and reported.
/// </summary>
internal static class SdkContractLines
{
    internal static string LineOf(SdkContractImportId id, SdkContractImported imported, DateTimeOffset at)
    {
        var ((source, commit), target) = (imported.Revision.Origin, imported.Target);
        return JsonSerializer.Serialize(new SdkContractLine(id.Text, target.Api.Value, target.Language.Value, imported.Revision.Version.Value,
            source.Repository.Forge.Identifier, source.Repository.Value, source.Path.Value, commit.Value, imported.Sdk.RepositoryId, StoreFiles.InstantText(at)), SdkContractLineJson.Default.SdkContractLine);
    }

    /// <summary>The identifier of the import of a line; none when the line cannot be read.</summary>
    internal static string? IdOf(string line, Action<string> skipped) => Read(line, skipped)?.Id;

    /// <summary>The imports of these lines, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static SdkContractImports ImportsOf(IEnumerable<string> lines, Action<string> skipped) =>
        new(lines.Select(line => Read(line, skipped)?.Imported).OfType<SdkContractImported>());

    private static (string Id, SdkContractImported Imported)? Read(string line, Action<string> skipped)
    {
        try
        {
            if (JsonSerializer.Deserialize(line, SdkContractLineJson.Default.SdkContractLine) is
                { Id: not null, Api: not null, Language: not null, Version: not null, Forge: not null, Repository: not null, Path: not null, Commit: not null, SdkRepository: not null } read)
            {
                var source = new ContractSource(new RepositoryName(Forge.Named(read.Forge), read.Repository), new RepositoryPath(read.Path));
                return (read.Id, new SdkContractImported(new KnownSdk(new SdkTarget(new ApiName(read.Api), ClientLanguage.OfSdk(read.Language)), read.SdkRepository),
                    new ContractRevision(new ApiVersion(read.Version), new ContractOrigin(source, new ContractCommit(read.Commit)))));
            }
        }
        catch (Exception error) when (error is JsonException or RepositoryLocationInvalidException or ClientLanguageNotAvailableException or ContractCommitInvalidException)
        {
            // Told below, as a line that misses a field.
        }

        skipped("a contract imported for an SDK repository that cannot be read");
        return null;
    }
}

/// <summary>One contract imported as a line. Additions only.</summary>
internal sealed record SdkContractLine(string Id, string Api, string Language, string Version, string Forge, string Repository, string Path, string Commit, string SdkRepository, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SdkContractLine))]
internal sealed partial class SdkContractLineJson : JsonSerializerContext;
