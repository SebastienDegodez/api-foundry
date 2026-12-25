using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A declaration of the sandbox repository as one JSON line (FR-604), the same in the file and in the database of the state: its
/// identifier, the forge, the repository, who declared it and when. The last line is in force: when it cannot be read, no
/// repository is told in its place, since Foundry would write to one an administrator left.
/// </summary>
internal static class SandboxRepositoryLines
{
    internal static string LineOf(SandboxDeclarationId id, SandboxRepository repository)
    {
        var (name, (by, at)) = repository;
        return JsonSerializer.Serialize(new SandboxRepositoryLine(id.Text, name.Forge.Identifier, name.Value, by.Name, StoreFiles.InstantText(at)), SandboxRepositoryLineJson.Default.SandboxRepositoryLine);
    }

    /// <summary>The repository of the last of these lines; none without a line. Fails with <see cref="InvalidDataException"/> when that line cannot be read.</summary>
    internal static SandboxRepository? CurrentOf(IReadOnlyList<string> lines) => lines.Count == 0 ? null : Read(lines[^1]);

    /// <summary>Whether one of these lines records this declaration.</summary>
    internal static bool Hold(IEnumerable<string> lines, SandboxDeclarationId id) => lines.Any(line => line.Contains(id.Text, StringComparison.Ordinal));

    private static SandboxRepository Read(string line)
    {
        try
        {
            var read = JsonSerializer.Deserialize(line, SandboxRepositoryLineJson.Default.SandboxRepositoryLine)!;
            return new SandboxRepository(new RepositoryName(Forge.Named(read.Forge), read.Repository), new PartnerDecisionTrace(new PartnerDecider(read.By), StoreFiles.Instant(read.At)));
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or RepositoryLocationInvalidException)
        {
            throw new InvalidDataException("The last declaration of the sandbox repository cannot be read: no mock is proposed until it is declared again", unreadable);
        }
    }
}

/// <summary>One declaration as a line. Additions only.</summary>
internal sealed record SandboxRepositoryLine(string Id, string Forge, string Repository, string By, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(SandboxRepositoryLine))]
internal sealed partial class SandboxRepositoryLineJson : JsonSerializerContext;
